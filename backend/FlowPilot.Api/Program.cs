using System.Text.Json;
using FlowPilot.Domain;
using FlowPilot.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});
builder.Services.AddFlowPilotInfrastructure(builder.Configuration);
builder.Services.AddSingleton<ConditionEvaluator>();

var app = builder.Build();

var allowedFields = new HashSet<string>(StringComparer.Ordinal) { "amount", "status", "customerName" };
var allowedOperators = new HashSet<string>(StringComparer.Ordinal) { "greaterThan", "greaterThanOrEqual", "lessThan", "lessThanOrEqual", "equals", "notEquals", "contains" };
var allowedActions = new HashSet<string>(StringComparer.Ordinal) { "createTask", "markForReview" };

app.UseCors();
app.MapOpenApi();
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "FlowPilot.Api" }));

await InitializeDatabaseAsync(app.Services);

app.MapGet("/api/dashboard", async (FlowPilotDbContext db, CancellationToken ct) =>
{
    var result = new
    {
        workflows = await db.Workflows.CountAsync(ct),
        activeWorkflows = await db.Workflows.CountAsync(x => x.IsActive, ct),
        requests = await db.Requests.CountAsync(ct),
        openTasks = await db.Tasks.CountAsync(x => x.Status == "Open", ct),
        auditEvents = await db.AuditEntries.CountAsync(ct)
    };
    return Results.Ok(result);
});

app.MapGet("/api/workflows", async (FlowPilotDbContext db, CancellationToken ct) =>
    Results.Ok(await db.Workflows.OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct)));

app.MapPost("/api/workflows", async (CreateWorkflowRequest input, FlowPilotDbContext db, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(input.Name))
        return Results.BadRequest(new { error = "Workflow name is required." });

    if (!allowedFields.Contains(input.ConditionField) || !allowedOperators.Contains(input.ConditionOperator))
        return Results.BadRequest(new { error = "Unsupported condition field or operator." });

    if (!allowedActions.Contains(input.ActionType))
        return Results.BadRequest(new { error = "Unsupported action type." });

    var workflow = new WorkflowDefinition
    {
        Name = input.Name.Trim(),
        Description = input.Description?.Trim() ?? string.Empty,
        TriggerType = "request.created",
        ConditionField = input.ConditionField,
        ConditionOperator = input.ConditionOperator,
        ConditionValue = input.ConditionValue,
        ActionType = input.ActionType,
        ActionConfigJson = JsonSerializer.Serialize(new { title = input.TaskTitle ?? "Review request" })
    };

    db.Workflows.Add(workflow);
    await db.SaveChangesAsync(ct);
    return Results.Created($"/api/workflows/{workflow.Id}", workflow);
});

app.MapPatch("/api/workflows/{id:guid}/toggle", async (Guid id, FlowPilotDbContext db, CancellationToken ct) =>
{
    var workflow = await db.Workflows.FindAsync(new object[] { id }, ct);
    if (workflow is null) return Results.NotFound();
    workflow.IsActive = !workflow.IsActive;
    await db.SaveChangesAsync(ct);
    return Results.Ok(workflow);
});

app.MapGet("/api/requests", async (FlowPilotDbContext db, CancellationToken ct) =>
    Results.Ok(await db.Requests.OrderByDescending(x => x.CreatedAtUtc).Take(50).ToListAsync(ct)));

app.MapPost("/api/requests", async (
    CreateBusinessRequest input,
    FlowPilotDbContext db,
    IEventPublisher publisher,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(input.CustomerName) || string.IsNullOrWhiteSpace(input.Email))
        return Results.BadRequest(new { error = "Customer name and email are required." });

    if (input.Amount < 0)
        return Results.BadRequest(new { error = "Amount cannot be negative." });

    var request = new BusinessRequest
    {
        CustomerName = input.CustomerName.Trim(),
        Email = input.Email.Trim(),
        Amount = input.Amount
    };

    db.Requests.Add(request);
    db.AuditEntries.Add(new AuditEntry
    {
        RequestId = request.Id,
        Stage = "request.created",
        Message = $"Request created for {request.CustomerName}.",
        Success = true
    });
    await db.SaveChangesAsync(ct);

    try
    {
        await publisher.PublishAsync(new RequestCreatedEvent(
            request.Id,
            request.CustomerName,
            request.Email,
            request.Amount,
            request.Status,
            request.CreatedAtUtc), ct);

        db.AuditEntries.Add(new AuditEntry
        {
            RequestId = request.Id,
            Stage = "event.published",
            Message = "request.created event published to the queue.",
            Success = true
        });
        await db.SaveChangesAsync(ct);
    }
    catch (Exception ex)
    {
        db.AuditEntries.Add(new AuditEntry
        {
            RequestId = request.Id,
            Stage = "event.publish.failed",
            Message = ex.Message,
            Success = false
        });
        await db.SaveChangesAsync(ct);
        return Results.Problem("The request was saved, but the automation event could not be published.");
    }

    return Results.Created($"/api/requests/{request.Id}", request);
});

app.MapGet("/api/tasks", async (FlowPilotDbContext db, CancellationToken ct) =>
    Results.Ok(await db.Tasks.OrderByDescending(x => x.CreatedAtUtc).Take(50).ToListAsync(ct)));

app.MapPatch("/api/tasks/{id:guid}/complete", async (Guid id, FlowPilotDbContext db, CancellationToken ct) =>
{
    var task = await db.Tasks.FindAsync(new object[] { id }, ct);
    if (task is null) return Results.NotFound();
    task.Status = "Done";
    await db.SaveChangesAsync(ct);
    return Results.Ok(task);
});

app.MapGet("/api/audit", async (FlowPilotDbContext db, CancellationToken ct) =>
    Results.Ok(await db.AuditEntries.OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync(ct)));

app.Run();

static async Task InitializeDatabaseAsync(IServiceProvider services)
{
    using var scope = services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<FlowPilotDbContext>();
    await db.Database.EnsureCreatedAsync();

    if (!await db.Workflows.AnyAsync())
    {
        db.Workflows.Add(new WorkflowDefinition
        {
            Name = "High-value request review",
            Description = "Creates a manager review task when a new request exceeds 5,000.",
            TriggerType = "request.created",
            ConditionField = "amount",
            ConditionOperator = "greaterThan",
            ConditionValue = "5000",
            ActionType = "createTask",
            ActionConfigJson = JsonSerializer.Serialize(new { title = "Manager approval required" })
        });
        await db.SaveChangesAsync();
    }
}

public sealed record CreateBusinessRequest(string CustomerName, string Email, decimal Amount);

public sealed record CreateWorkflowRequest(
    string Name,
    string? Description,
    string ConditionField,
    string ConditionOperator,
    string ConditionValue,
    string ActionType,
    string? TaskTitle);
