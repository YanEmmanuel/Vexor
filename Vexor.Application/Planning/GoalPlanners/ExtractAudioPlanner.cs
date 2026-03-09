using Vexor.Abstractions;
using Vexor.Domain.Intent;

namespace Vexor.Planning.GoalPlanners;

public sealed class ExtractAudioPlanner : IGoalPlanner
{
    public string GoalKind => IntentGoalKinds.ExtractAudio;

    public void Apply(GoalPlannerContext context, IntentGoal goal)
    {
        var format = PlanningUtilities.NormalizeKey(goal.Get("format") ?? context.Intent.Output.ContainerFormat);

        context.RemoveVideo();

        if (!string.IsNullOrWhiteSpace(format))
        {
            context.SetContainerFormat(format);
        }

        context.AddOutputTag("audio");
        context.AddStep(GoalKind, "Extract audio", "Drop the video stream and keep only audio in the final output.");
    }
}
