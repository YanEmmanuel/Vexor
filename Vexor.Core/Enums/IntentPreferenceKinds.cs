namespace Vexor.Domain.Intent;

public static class IntentPreferenceKinds
{
    public const string Quality = "quality";
    public const string Speed = "speed";
    public const string PreserveAudio = "preserve_audio";
    public const string CropSafety = "crop_safety";
    public const string Flexibility = "flexibility";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Quality,
        Speed,
        PreserveAudio,
        CropSafety,
        Flexibility
    };
}
