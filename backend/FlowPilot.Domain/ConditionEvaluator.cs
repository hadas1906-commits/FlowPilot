using System.Globalization;

namespace FlowPilot.Domain;

public sealed class ConditionEvaluator
{
    public ConditionResult Evaluate(WorkflowDefinition workflow, BusinessRequest request)
    {
        return workflow.ConditionField switch
        {
            "amount" => EvaluateDecimal(workflow, request.Amount),
            "status" => EvaluateString(workflow, request.Status),
            "customerName" => EvaluateString(workflow, request.CustomerName),
            _ => new ConditionResult(false, $"Unsupported field '{workflow.ConditionField}'.")
        };
    }

    private static ConditionResult EvaluateDecimal(WorkflowDefinition workflow, decimal actual)
    {
        if (!decimal.TryParse(workflow.ConditionValue, NumberStyles.Number, CultureInfo.InvariantCulture, out var expected))
            return new ConditionResult(false, "Condition value is not a valid number.");

        var result = workflow.ConditionOperator switch
        {
            "greaterThan" => actual > expected,
            "greaterThanOrEqual" => actual >= expected,
            "lessThan" => actual < expected,
            "lessThanOrEqual" => actual <= expected,
            "equals" => actual == expected,
            _ => false
        };

        return new ConditionResult(
            result,
            $"amount {workflow.ConditionOperator} {expected} => {result} (actual: {actual})");
    }

    private static ConditionResult EvaluateString(WorkflowDefinition workflow, string actual)
    {
        var expected = workflow.ConditionValue;
        var result = workflow.ConditionOperator switch
        {
            "equals" => string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase),
            "notEquals" => !string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase),
            "contains" => actual.Contains(expected, StringComparison.OrdinalIgnoreCase),
            _ => false
        };

        return new ConditionResult(
            result,
            $"{workflow.ConditionField} {workflow.ConditionOperator} '{expected}' => {result}");
    }
}
