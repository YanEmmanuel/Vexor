using Vexor.Abstractions;
using Vexor.Domain.Intent;

namespace Vexor.Planning.GoalPlanners;

public sealed class CropFramePlanner : IGoalPlanner
{
    public string GoalKind => IntentGoalKinds.CropFrame;

    public void Apply(GoalPlannerContext context, IntentGoal goal)
    {
        var aspectRatio = goal.Get("aspect_ratio") ?? context.FindConstraintValue(IntentConstraintKinds.AspectRatio);
        var strategy = PlanningUtilities.NormalizeKey(goal.Get("strategy"));
        var filter = string.Equals(strategy, "pad", StringComparison.OrdinalIgnoreCase)
            ? PlanningUtilities.BuildPadForAspectRatio(aspectRatio ?? string.Empty)
            : PlanningUtilities.BuildCenteredCropForAspectRatio(aspectRatio ?? string.Empty);

        if (!string.IsNullOrWhiteSpace(filter))
        {
            context.AddVideoFilter(filter);
            context.AddOutputTag((aspectRatio ?? "crop").Replace(':', 'x'));
            context.AddStep(
                GoalKind,
                string.Equals(strategy, "pad", StringComparison.OrdinalIgnoreCase) ? "Pad frame" : "Crop frame",
                string.Equals(strategy, "pad", StringComparison.OrdinalIgnoreCase)
                    ? $"Add padding to fit the {aspectRatio} frame."
                    : $"Crop the frame to {aspectRatio} while keeping the center composition.");
            return;
        }

        var width = goal.Get("width");
        var height = goal.Get("height");

        if (!string.IsNullOrWhiteSpace(width) && !string.IsNullOrWhiteSpace(height))
        {
            context.AddVideoFilter($"crop={width}:{height}");
            context.AddOutputTag($"crop_{width}x{height}");
            context.AddStep(GoalKind, "Crop frame", $"Crop the frame to {width}x{height}.");
        }
    }
}
