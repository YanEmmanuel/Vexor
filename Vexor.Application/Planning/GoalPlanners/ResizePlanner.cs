using Vexor.Abstractions;
using Vexor.Domain.Intent;

namespace Vexor.Planning.GoalPlanners;

public sealed class ResizePlanner : IGoalPlanner
{
    public string GoalKind => IntentGoalKinds.Resize;

    public void Apply(GoalPlannerContext context, IntentGoal goal)
    {
        var value = goal.Get("resolution");

        if (string.IsNullOrWhiteSpace(value) ||
            !PlanningUtilities.TryParseResolution(value, out var width, out var height))
        {
            return;
        }

        context.AddVideoFilter(PlanningUtilities.BuildScaleFilter(width, height));
        context.AddOutputTag(value.Replace(':', 'x'));
        context.AddStep(GoalKind, "Resize", $"Resize the media toward {value}.");
    }
}
