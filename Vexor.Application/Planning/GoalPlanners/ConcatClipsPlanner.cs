using System.Text;
using Vexor.Abstractions;
using Vexor.Domain.Intent;

namespace Vexor.Planning.GoalPlanners;

public sealed class ConcatClipsPlanner : IGoalPlanner
{
    public string GoalKind => IntentGoalKinds.ConcatClips;

    public void Apply(GoalPlannerContext context, IntentGoal goal)
    {
        var inputs = context.Inputs;

        if (inputs.Count < 2)
        {
            return;
        }

        var filterBuilder = new StringBuilder();

        for (var index = 0; index < inputs.Count; index++)
        {
            filterBuilder.Append($"[{index}:v:0][{index}:a:0]");
        }

        filterBuilder.Append($"concat=n={inputs.Count}:v=1:a=1[v][a]");

        context.SetFilterComplex(filterBuilder.ToString());
        context.AddMapOptions("-map", "[v]", "-map", "[a]");
        context.SetContainerFormat("mp4");
        context.SetVideoCodec("libx264");
        context.SetAudioCodec("aac");
        context.AddCodecOptions("-pix_fmt", "yuv420p");
        context.AddOutputTag("concat");
        context.AddStep(GoalKind, "Concatenate clips", $"Join {inputs.Count} clips into one continuous output.");
    }
}
