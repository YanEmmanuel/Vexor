namespace Vexor.AI;

public sealed class EmbeddedModelSpec
{
    public required string Id { get; init; }

    public required string Version { get; init; }

    public required string FileName { get; init; }

    public required Uri DownloadUri { get; init; }

    public string? Sha256 { get; init; }

    public static EmbeddedModelSpec Default { get; } = new()
    {
        Id = "qwen2.5-0.5b-instruct-q4_k_m",
        Version = "1",
        FileName = "qwen2.5-0.5b-instruct-q4_k_m.gguf",
        DownloadUri = new Uri("https://huggingface.co/Qwen/Qwen2.5-0.5B-Instruct-GGUF/resolve/main/qwen2.5-0.5b-instruct-q4_k_m.gguf?download=true")
    };
}
