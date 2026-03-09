using Vexor.Abstractions;
using Vexor.Domain.Intent;

namespace Vexor.Planning.GoalPlanners;

public sealed class TrimTimePlanner : IGoalPlanner
{
    public string GoalKind => IntentGoalKinds.TrimTime;

    public void Apply(GoalPlannerContext context, IntentGoal goal)
    {
        var resolved = ApproximateTrimConstraintResolver.Resolve(goal, context.MediaProfile);
        var start = resolved.Start;
        var end = resolved.End;

        if (string.IsNullOrWhiteSpace(start) && string.IsNullOrWhiteSpace(end))
        {
            return;
        }

        if (resolved.SkipTrim)
        {
            if (!string.IsNullOrWhiteSpace(resolved.Note))
            {
                context.AddNote(resolved.Note);
            }

            return;
        }

        if (!string.IsNullOrWhiteSpace(start))
        {
            context.AddOutputOptions("-ss", start);
        }

        if (!string.IsNullOrWhiteSpace(end))
        {
            context.AddOutputOptions("-to", end);
        }

        context.AddOutputTag("trimmed");
        context.AddStep(
            GoalKind,
            "Trim time range",
            resolved.IsApproximate
                ? $"Trim media from the beginning to approximately {end ?? "the target time"}."
                : $"Trim media between {start ?? "start"} and {end ?? "end"}.");
    }
}
