using Vexor.Abstractions;
using Vexor.Domain.Intent;
using Vexor.Domain.Media;
using Vexor.Domain.Planning;
using Vexor.Validation;

namespace Vexor.Planning;

public sealed class ExecutionPlanComposer : IExecutionPlanComposer
{
    private readonly IReadOnlyDictionary<string, IGoalPlanner> _planners;

    public ExecutionPlanComposer(IEnumerable<IGoalPlanner> planners)
    {
        _planners = planners.ToDictionary(planner => planner.GoalKind, StringComparer.OrdinalIgnoreCase);
    }

    public Task<ValidationResult<ExecutionPlan>> ComposeAsync(
        MediaIntent intent,
        MediaProfile? mediaProfile,
        CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();
        var context = new GoalPlannerContext(intent, mediaProfile);

        foreach (var goal in intent.Goals)
        {
            var goalKind = PlanningUtilities.NormalizeKey(goal.Kind);

            if (string.IsNullOrWhiteSpace(goalKind))
            {
                errors.Add("Encountered a goal without a kind.");
                continue;
            }

            if (!_planners.TryGetValue(goalKind, out var planner))
            {
                errors.Add($"No planner is registered for goal '{goalKind}'.");
                continue;
            }

            planner.Apply(context, goal);
        }

        if (errors.Count > 0)
        {
            return Task.FromResult(ValidationResult<ExecutionPlan>.Failure(errors));
        }

        ApplyFinalDefaults(context);
        return Task.FromResult(ValidationResult<ExecutionPlan>.Success(context.BuildPlan()));
    }

    private static void ApplyFinalDefaults(GoalPlannerContext context)
    {
        var outputFormat = PlanningUtilities.NormalizeKey(
            context.ContainerFormat ??
            context.FindConstraintValue(IntentConstraintKinds.OutputFormat) ??
            context.Intent.Output.ContainerFormat);

        if (string.IsNullOrWhiteSpace(outputFormat))
        {
            outputFormat = context.HasGoal(IntentGoalKinds.ExtractAudio)
                ? "mp3"
                : context.HasGoal(IntentGoalKinds.CreateGif)
                    ? "gif"
                    : context.HasGoal(IntentGoalKinds.GenerateThumbnail)
                        ? "jpg"
                        : "mp4";
        }

        context.SetContainerFormat(outputFormat);

        switch (outputFormat)
        {
            case "mp4":
            case "mov":
            case "mkv":
                context.SetVideoCodec(context.VideoCodec ?? "libx264");
                context.SetAudioCodec(context.AudioCodec ?? "aac");
                context.AddCodecOptions("-pix_fmt", "yuv420p");
                break;
            case "webm":
                context.SetVideoCodec(context.VideoCodec ?? "libvpx-vp9");
                context.SetAudioCodec(context.AudioCodec ?? "libopus");
                break;
            case "mp3":
                context.RemoveVideo();
                context.SetAudioCodec(context.AudioCodec ?? "libmp3lame");
                context.AddCodecOptions("-q:a", "2");
                break;
            case "wav":
                context.RemoveVideo();
                context.SetAudioCodec(context.AudioCodec ?? "pcm_s16le");
                break;
            case "aac":
            case "m4a":
                context.RemoveVideo();
                context.SetAudioCodec(context.AudioCodec ?? "aac");
                context.AddCodecOptions("-b:a", "192k");
                break;
            case "flac":
                context.RemoveVideo();
                context.SetAudioCodec(context.AudioCodec ?? "flac");
                break;
            case "gif":
                context.RemoveAudio();
                break;
            case "jpg":
            case "jpeg":
            case "png":
                context.RemoveAudio();
                context.AddOutputOptions("-frames:v", "1");
                break;
        }
    }
}
