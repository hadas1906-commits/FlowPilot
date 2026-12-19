using FlowPilot.Domain;
using Xunit;

namespace FlowPilot.Tests;

public sealed class ConditionEvaluatorTests
{
    private readonly ConditionEvaluator _evaluator = new();

    [Fact]
    public void AmountGreaterThan_Matches_WhenAmountIsHigher()
    {
        var workflow = Workflow("amount", "greaterThan", "5000");
        var request = Request(amount: 7200);

        var result = _evaluator.Evaluate(workflow, request);

        Assert.True(result.IsMatch);
    }

    [Fact]
    public void AmountGreaterThan_DoesNotMatch_WhenAmountEqualsThreshold()
    {
        var workflow = Workflow("amount", "greaterThan", "5000");
        var request = Request(amount: 5000);

        var result = _evaluator.Evaluate(workflow, request);

        Assert.False(result.IsMatch);
    }

    [Fact]
    public void CustomerContains_IsCaseInsensitive()
    {
        var workflow = Workflow("customerName", "contains", "acme");
        var request = Request(customer: "ACME North");

        var result = _evaluator.Evaluate(workflow, request);

        Assert.True(result.IsMatch);
    }

    [Fact]
    public void InvalidNumericCondition_DoesNotMatch()
    {
        var workflow = Workflow("amount", "greaterThan", "not-a-number");
        var request = Request(amount: 7200);

        var result = _evaluator.Evaluate(workflow, request);

        Assert.False(result.IsMatch);
        Assert.Contains("valid number", result.Explanation);
    }

    private static WorkflowDefinition Workflow(string field, string op, string value) => new()
    {
        ConditionField = field,
        ConditionOperator = op,
        ConditionValue = value
    };

    private static BusinessRequest Request(decimal amount = 1000, string customer = "Demo Customer") => new()
    {
        CustomerName = customer,
        Email = "demo@example.com",
        Amount = amount
    };
}
