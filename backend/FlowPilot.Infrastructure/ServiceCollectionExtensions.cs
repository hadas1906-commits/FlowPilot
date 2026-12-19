using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FlowPilot.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFlowPilotInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres is required.");

        services.AddDbContext<FlowPilotDbContext>(options => options.UseNpgsql(connectionString));

        var rabbitSection = configuration.GetSection("RabbitMq");
        services.Configure<RabbitMqOptions>(options =>
        {
            options.HostName = rabbitSection["HostName"] ?? options.HostName;
            options.Port = int.TryParse(rabbitSection["Port"], out var port) ? port : options.Port;
            options.UserName = rabbitSection["UserName"] ?? options.UserName;
            options.Password = rabbitSection["Password"] ?? options.Password;
            options.QueueName = rabbitSection["QueueName"] ?? options.QueueName;
        });

        services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
        return services;
    }
}
