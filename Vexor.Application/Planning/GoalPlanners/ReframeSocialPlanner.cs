using Vexor.Abstractions;
using Vexor.Domain.Intent;
using Vexor.Planning.Presets;

namespace Vexor.Planning.GoalPlanners;

public sealed class ReframeSocialPlanner : IGoalPlanner
{
    public string GoalKind => IntentGoalKinds.ReframeSocial;

    public void Apply(GoalPlannerContext context, IntentGoal goal)
    {
        var platform = PlanningUtilities.NormalizeKey(
            goal.Get("platform") ??
            context.Intent.Output.Preset ??
            context.FindConstraintValue(IntentConstraintKinds.Compatibility));

        if (!SocialPresetCatalog.TryGet(platform, out var preset))
        {
            return;
        }

        var presetDisplayName = PlanningUtilities.GetPresetDisplayName(preset.Name);
        var preferSaferCrop = string.Equals(
            context.FindPreferenceValue(IntentPreferenceKinds.CropSafety),
            "high",
            StringComparison.OrdinalIgnoreCase);
        context.ActivePreset = preset;
        context.SetPreset(preset.Name);
        context.SetContainerFormat(preset.ContainerFormat);
        context.SetVideoCodec(preset.VideoCodec);
        context.SetAudioCodec(preset.AudioCodec);
        context.AddCodecOptions("-preset", preset.VideoPreset, "-crf", preset.Crf, "-b:a", preset.AudioBitrate, "-pix_fmt", "yuv420p");
        context.AddOutputTag(preset.Name);
        context.AddNote($"{presetDisplayName} preset selected {(string.IsNullOrWhiteSpace(preset.AspectRatio) ? "with platform defaults" : $"for {preset.AspectRatio} output")} and {preset.ContainerFormat.ToUpperInvariant()} compatibility defaults.");

        if (!string.IsNullOrWhiteSpace(preset.AspectRatio))
        {
            context.AddVideoFilter(preferSaferCrop
                ? PlanningUtilities.BuildPadForAspectRatio(preset.AspectRatio)
                : PlanningUtilities.BuildCenteredCropForAspectRatio(preset.AspectRatio));
        }

        context.AddVideoFilter(PlanningUtilities.BuildScaleFilter(preset.TargetWidth, preset.TargetHeight));
        if (preferSaferCrop)
        {
            context.AddNote("High crop-safety preference detected; padding is preferred to avoid cutting important content.");
        }

        context.AddStep(GoalKind, $"Reframe for {presetDisplayName}", $"Reframe to the {presetDisplayName} preset using {preset.AspectRatio ?? "platform defaults"}.");
    }
}
