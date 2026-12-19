using FlowPilot.Domain;
using FlowPilot.Infrastructure;
using FlowPilot.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddFlowPilotInfrastructure(builder.Configuration);
builder.Services.AddSingleton<ConditionEvaluator>();
builder.Services.AddHostedService<AutomationWorker>();

await builder.Build().RunAsync();
