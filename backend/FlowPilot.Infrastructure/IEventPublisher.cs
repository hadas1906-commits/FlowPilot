using FlowPilot.Domain;

namespace FlowPilot.Infrastructure;

public interface IEventPublisher
{
    Task PublishAsync(RequestCreatedEvent message, CancellationToken cancellationToken = default);
}
