using Vexor.Abstractions;
using Vexor.Domain.Intent;

namespace Vexor.Planning.GoalPlanners;

public sealed class CreateGifPlanner : IGoalPlanner
{
    public string GoalKind => IntentGoalKinds.CreateGif;

    public void Apply(GoalPlannerContext context, IntentGoal goal)
    {
        context.RemoveAudio();
        context.SetContainerFormat("gif");
        context.AddVideoFilter("fps=12");
        context.AddVideoFilter("scale=640:-1:flags=lanczos");
        context.AddOutputOptions("-loop", "0");
        context.AddOutputTag("gif");
        context.AddStep(GoalKind, "Create GIF", "Render the result as an animated GIF.");
    }
}
