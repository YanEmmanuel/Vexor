using Vexor.Domain.Planning;

namespace Vexor.Planning;

internal static class PlanNormalizer
{
    public static ExecutionPlan Normalize(ExecutionPlan plan)
    {
        var videoFilters = FilterDeduplicator.Deduplicate(plan.VideoFilters, "video");
        var audioFilters = FilterDeduplicator.Deduplicate(plan.AudioFilters, "audio");
        var codecOptions = OptionDeduplicator.Deduplicate(plan.CodecOptions, "codec");
        var outputOptions = OptionDeduplicator.Deduplicate(plan.OutputOptions, "output");

        var notes = plan.Notes
            .Concat(videoFilters.Notes)
            .Concat(audioFilters.Notes)
            .Concat(codecOptions.Notes)
            .Concat(outputOptions.Notes)
            .Where(note => !string.IsNullOrWhiteSpace(note))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new ExecutionPlan
        {
            Executable = plan.Executable,
            Description = plan.Description,
            Inputs = plan.Inputs,
            Steps = plan.Steps,
            Notes = notes,
            GlobalOptions = plan.GlobalOptions,
            FilterComplex = plan.FilterComplex,
            VideoFilters = videoFilters.Values,
            AudioFilters = audioFilters.Values,
            MapOptions = plan.MapOptions,
            CodecOptions = codecOptions.Values,
            OutputOptions = outputOptions.Values,
            Output = plan.Output
        };
    }
}
