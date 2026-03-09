using Vexor.Domain.Intent;

namespace Vexor.Domain.Planning;

public sealed class ExecutionPlan
{
    public string Executable { get; init; } = "ffmpeg";

    public string Description { get; init; } = string.Empty;

    public IReadOnlyList<ExecutionInput> Inputs { get; init; } = Array.Empty<ExecutionInput>();

    public IReadOnlyList<PlanStep> Steps { get; init; } = Array.Empty<PlanStep>();

    public IReadOnlyList<string> Notes { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> GlobalOptions { get; init; } = Array.Empty<string>();

    public string? FilterComplex { get; init; }

    public IReadOnlyList<string> VideoFilters { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> AudioFilters { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> MapOptions { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> CodecOptions { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> OutputOptions { get; init; } = Array.Empty<string>();

    public OutputTarget Output { get; init; } = new();
}
