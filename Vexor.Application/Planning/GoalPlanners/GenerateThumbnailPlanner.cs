using Vexor.Abstractions;
using Vexor.Domain.Intent;

namespace Vexor.Planning.GoalPlanners;

public sealed class GenerateThumbnailPlanner : IGoalPlanner
{
    public string GoalKind => IntentGoalKinds.GenerateThumbnail;

    public void Apply(GoalPlannerContext context, IntentGoal goal)
    {
        var at = goal.Get("time");

        if (!string.IsNullOrWhiteSpace(at))
        {
            context.AddOutputOptions("-ss", at);
        }

        context.RemoveAudio();
        context.SetContainerFormat("jpg");
        context.AddOutputOptions("-frames:v", "1");
        context.AddOutputTag("thumbnail");
        context.AddStep(GoalKind, "Generate thumbnail", $"Export a single thumbnail frame{(string.IsNullOrWhiteSpace(at) ? "." : $" at {at}.")}");
    }
}
