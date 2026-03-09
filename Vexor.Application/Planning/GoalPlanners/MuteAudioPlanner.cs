using Vexor.Abstractions;
using Vexor.Domain.Intent;

namespace Vexor.Planning.GoalPlanners;

public sealed class MuteAudioPlanner : IGoalPlanner
{
    public string GoalKind => IntentGoalKinds.MuteAudio;

    public void Apply(GoalPlannerContext context, IntentGoal goal)
    {
        context.RemoveAudio();
        context.AddOutputTag("muted");
        context.AddStep(GoalKind, "Mute audio", "Remove the audio stream from the output.");
    }
}
