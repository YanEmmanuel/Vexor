using Vexor.Abstractions;
using Vexor.Domain.Intent;

namespace Vexor.Planning.GoalPlanners;

public sealed class ConvertFormatPlanner : IGoalPlanner
{
    public string GoalKind => IntentGoalKinds.ConvertFormat;

    public void Apply(GoalPlannerContext context, IntentGoal goal)
    {
        var format = PlanningUtilities.NormalizeKey(
            goal.Get("format") ??
            context.FindConstraintValue(IntentConstraintKinds.OutputFormat) ??
            context.Intent.Output.ContainerFormat);

        if (string.IsNullOrWhiteSpace(format))
        {
            return;
        }

        context.SetContainerFormat(format);
        context.AddOutputTag(format);
        context.AddStep(GoalKind, $"Convert to {format}", $"Change the output container/format to {format}.");
    }
}
