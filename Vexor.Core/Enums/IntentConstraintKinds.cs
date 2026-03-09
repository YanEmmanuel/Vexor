namespace Vexor.Domain.Intent;

public static class IntentConstraintKinds
{
    public const string OutputFormat = "output_format";
    public const string Compatibility = "compatibility";
    public const string AspectRatio = "aspect_ratio";
    public const string MaxFileSize = "max_file_size";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        OutputFormat,
        Compatibility,
        AspectRatio,
        MaxFileSize
    };
}
