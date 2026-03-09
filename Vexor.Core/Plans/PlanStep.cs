namespace Vexor.Domain.Planning;

public sealed class PlanStep
{
    public int Order { get; init; }

    public string GoalKind { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;
}
