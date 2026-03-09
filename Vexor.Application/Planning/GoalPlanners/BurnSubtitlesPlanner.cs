using Vexor.Abstractions;
using Vexor.Domain.Intent;

namespace Vexor.Planning.GoalPlanners;

public sealed class BurnSubtitlesPlanner : IGoalPlanner
{
    public string GoalKind => IntentGoalKinds.BurnSubtitles;

    public void Apply(GoalPlannerContext context, IntentGoal goal)
    {
        var subtitleFile = goal.Get("subtitle_file");

        if (string.IsNullOrWhiteSpace(subtitleFile))
        {
            return;
        }

        var escapedPath = subtitleFile.Replace("\\", "\\\\").Replace("'", "\\'");
        context.AddVideoFilter($"subtitles='{escapedPath}'");
        context.AddOutputTag("subtitled");
        context.AddStep(GoalKind, "Burn subtitles", $"Render subtitles from {Path.GetFileName(subtitleFile)} into the video frames.");
    }
}
