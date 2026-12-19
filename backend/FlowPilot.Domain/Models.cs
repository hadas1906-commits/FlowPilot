namespace FlowPilot.Domain;

public sealed class WorkflowDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public string TriggerType { get; set; } = "request.created";
    public string ConditionField { get; set; } = "amount";
    public string ConditionOperator { get; set; } = "greaterThan";
    public string ConditionValue { get; set; } = "0";
    public string ActionType { get; set; } = "createTask";
    public string ActionConfigJson { get; set; } = "{}";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class BusinessRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string CustomerName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Status { get; set; } = "New";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class TaskItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RequestId { get; set; }
    public Guid WorkflowId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = "Open";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class AuditEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? WorkflowId { get; set; }
    public Guid? RequestId { get; set; }
    public string Stage { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool Success { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed record RequestCreatedEvent(
    Guid RequestId,
    string CustomerName,
    string Email,
    decimal Amount,
    string Status,
    DateTime CreatedAtUtc);

public sealed record ConditionResult(bool IsMatch, string Explanation);
