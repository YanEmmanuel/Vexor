using Vexor.Abstractions;
using Vexor.Domain.Intent;

namespace Vexor.Planning.GoalPlanners;

public sealed class AdvancedFfmpegPlanner : IGoalPlanner
{
    public string GoalKind => IntentGoalKinds.AdvancedFfmpeg;

    public void Apply(GoalPlannerContext context, IntentGoal goal)
    {
        var globalOptions = FfmpegArgumentTokenizer.Tokenize(goal.Get("global_options"));
        var ffmpegArgs = FfmpegArgumentTokenizer.Tokenize(goal.Get("ffmpeg_args"));
        var videoFilter = goal.Get("video_filter");
        var audioFilter = goal.Get("audio_filter");
        var filterComplex = goal.Get("filter_complex");

        if (globalOptions.Count > 0)
        {
            context.AddGlobalOptions(globalOptions.ToArray());
        }

        if (!string.IsNullOrWhiteSpace(videoFilter))
        {
            context.AddVideoFilter(videoFilter);
        }

        if (!string.IsNullOrWhiteSpace(audioFilter))
        {
            context.AddAudioFilter(audioFilter);
        }

        if (!string.IsNullOrWhiteSpace(filterComplex))
        {
            context.SetFilterComplex(filterComplex);
        }

        if (ffmpegArgs.Count > 0)
        {
            context.AddOutputOptions(ffmpegArgs.ToArray());
        }

        context.AddStep(GoalKind, "Apply advanced FFmpeg options", "Append explicit FFmpeg filters and options that fall outside the built-in intent catalog.");
    }
}
