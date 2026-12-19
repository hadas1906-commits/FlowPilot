using System.Text;
using System.Text.Json;
using FlowPilot.Domain;
using FlowPilot.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace FlowPilot.Worker;

public sealed class AutomationWorker(
    IServiceScopeFactory scopeFactory,
    ConditionEvaluator evaluator,
    IOptions<RabbitMqOptions> options,
    ILogger<AutomationWorker> logger) : BackgroundService
{
    private readonly RabbitMqOptions _options = options.Value;
    private IConnection? _connection;
    private IModel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await ConnectWithRetryAsync(stoppingToken);
        if (_channel is null) return;

        _channel.BasicQos(0, 8, false);
        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += HandleMessageAsync;
        _channel.BasicConsume(_options.QueueName, autoAck: false, consumer);

        logger.LogInformation("Automation worker is consuming queue {QueueName}", _options.QueueName);
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task ConnectWithRetryAsync(CancellationToken ct)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            DispatchConsumersAsync = true,
            AutomaticRecoveryEnabled = true
        };

        while (!ct.IsCancellationRequested)
        {
            try
            {
                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _channel.QueueDeclare(_options.QueueName, durable: true, exclusive: false, autoDelete: false);
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "RabbitMQ is not ready. Retrying in 3 seconds.");
                await Task.Delay(TimeSpan.FromSeconds(3), ct);
            }
        }
    }

    private async Task HandleMessageAsync(object sender, BasicDeliverEventArgs args)
    {
        if (_channel is null) return;

        try
        {
            var json = Encoding.UTF8.GetString(args.Body.ToArray());
            var message = JsonSerializer.Deserialize<RequestCreatedEvent>(json)
                ?? throw new InvalidOperationException("Queue message could not be deserialized.");

            await ProcessRequestCreatedAsync(message);
            _channel.BasicAck(args.DeliveryTag, multiple: false);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to process automation message.");
            _channel.BasicNack(args.DeliveryTag, multiple: false, requeue: false);
        }
    }

    private async Task ProcessRequestCreatedAsync(RequestCreatedEvent message)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FlowPilotDbContext>();

        var request = await db.Requests.FirstOrDefaultAsync(x => x.Id == message.RequestId);
        if (request is null)
            throw new InvalidOperationException($"Request {message.RequestId} was not found.");

        var workflows = await db.Workflows
            .Where(x => x.IsActive && x.TriggerType == "request.created")
            .OrderBy(x => x.CreatedAtUtc)
            .ToListAsync();

        foreach (var workflow in workflows)
        {
            var result = evaluator.Evaluate(workflow, request);
            db.AuditEntries.Add(new AuditEntry
            {
                WorkflowId = workflow.Id,
                RequestId = request.Id,
                Stage = "condition.evaluated",
                Message = $"{workflow.Name}: {result.Explanation}",
                Success = result.IsMatch
            });

            if (!result.IsMatch) continue;

            switch (workflow.ActionType)
            {
                case "createTask":
                    var title = GetTaskTitle(workflow.ActionConfigJson);
                    db.Tasks.Add(new TaskItem
                    {
                        RequestId = request.Id,
                        WorkflowId = workflow.Id,
                        Title = title
                    });
                    db.AuditEntries.Add(new AuditEntry
                    {
                        WorkflowId = workflow.Id,
                        RequestId = request.Id,
                        Stage = "action.executed",
                        Message = $"Task created: {title}",
                        Success = true
                    });
                    break;

                case "markForReview":
                    request.Status = "Review";
                    db.AuditEntries.Add(new AuditEntry
                    {
                        WorkflowId = workflow.Id,
                        RequestId = request.Id,
                        Stage = "action.executed",
                        Message = "Request status changed to Review.",
                        Success = true
                    });
                    break;
            }
        }

        await db.SaveChangesAsync();
    }

    private static string GetTaskTitle(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("title", out var title) && !string.IsNullOrWhiteSpace(title.GetString())
                ? title.GetString()!
                : "Review request";
        }
        catch (JsonException)
        {
            return "Review request";
        }
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
