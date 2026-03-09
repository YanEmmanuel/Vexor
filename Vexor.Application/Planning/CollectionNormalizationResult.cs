namespace Vexor.Planning;

internal sealed record CollectionNormalizationResult(
    IReadOnlyList<string> Values,
    IReadOnlyList<string> Notes);
