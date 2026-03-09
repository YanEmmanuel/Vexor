using Vexor.Abstractions;
using Vexor.Domain.Intent;
using Vexor.Planning.Presets;

namespace Vexor.Planning.GoalPlanners;

public sealed class ReduceSizePlanner : IGoalPlanner
{
    public string GoalKind => IntentGoalKinds.ReduceSize;

    public void Apply(GoalPlannerContext context, IntentGoal goal)
    {
        var quality = PlanningUtilities.GetPreferredQuality(
            context.FindPreferenceValue(IntentPreferenceKinds.Quality) ?? goal.Get("quality"));
        var compatibility = PlanningUtilities.NormalizeKey(context.FindConstraintValue(IntentConstraintKinds.Compatibility));

        SocialPresetCatalog.TryGet(compatibility, out var preset);
        preset ??= context.ActivePreset;

        var ffmpegPreset = quality switch
        {
            "high" => "slow",
            "balanced" => preset?.VideoPreset ?? "medium",
            _ => preset?.VideoPreset ?? "veryfast"
        };

        var crf = quality switch
        {
            "high" => "20",
            "balanced" => preset?.Crf ?? "24",
            _ => preset?.Crf ?? "29"
        };

        var audioBitrate = quality switch
        {
            "high" => "160k",
            "balanced" => preset?.AudioBitrate ?? "128k",
            _ => preset?.AudioBitrate ?? "96k"
        };

        if (preset?.TargetWidth is > 0 || preset?.TargetHeight is > 0)
        {
            var needsResize = context.MediaProfile?.Width is null ||
                              context.MediaProfile?.Height is null ||
                              context.MediaProfile.Width > preset.TargetWidth ||
                              context.MediaProfile.Height > preset.TargetHeight;

            if (needsResize)
            {
                context.AddVideoFilter(PlanningUtilities.BuildScaleFilter(preset.TargetWidth, preset.TargetHeight));
            }

            context.SetPreset(preset.Name);
            context.AddOutputTag(preset.Name);
        }
        else if (context.MediaProfile?.Width is > 1280)
        {
            context.AddVideoFilter("scale=1280:-2:force_original_aspect_ratio=decrease");
        }

        context.SetContainerFormat("mp4");
        context.SetVideoCodec("libx264");
        context.SetAudioCodec("aac");
        context.AddCodecOptions("-preset", ffmpegPreset, "-crf", crf, "-b:a", audioBitrate, "-pix_fmt", "yuv420p");
        context.AddOutputTag("smaller");
        context.AddStep(GoalKind, "Reduce size", $"Compress with {quality} quality bias for a smaller output.");
    }
}
