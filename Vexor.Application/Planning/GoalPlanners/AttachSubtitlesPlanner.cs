using Vexor.Abstractions;
using Vexor.Domain.Intent;

namespace Vexor.Planning.GoalPlanners;

public sealed class AttachSubtitlesPlanner : IGoalPlanner
{
    public string GoalKind => IntentGoalKinds.AttachSubtitles;

    public void Apply(GoalPlannerContext context, IntentGoal goal)
    {
        var subtitleFile = goal.Get("subtitle_file");
        var language = goal.Get("language");

        if (string.IsNullOrWhiteSpace(subtitleFile))
        {
            return;
        }

        var subtitleInputIndex = context.AddInput(subtitleFile);
        context.AddMapOptions("-map", "0", "-map", $"{subtitleInputIndex}:0");
        context.AddCodecOptions("-c:s", ResolveSubtitleCodec(context));

        if (!string.IsNullOrWhiteSpace(language))
        {
            context.AddOutputOptions("-metadata:s:s:0", $"language={language}");
        }

        context.AddOutputTag("subtitled");
        context.AddStep(GoalKind, "Attach subtitles", $"Mux subtitles from {Path.GetFileName(subtitleFile)} as a selectable subtitle track.");
    }

    private static string ResolveSubtitleCodec(GoalPlannerContext context)
    {
        var outputFormat = PlanningUtilities.NormalizeKey(
            context.ContainerFormat ??
            context.FindConstraintValue(IntentConstraintKinds.OutputFormat) ??
            context.Intent.Output.ContainerFormat) ?? "mp4";

        return outputFormat switch
        {
            "mkv" => "srt",
            "webm" => "webvtt",
            _ => "mov_text"
        };
    }
}
