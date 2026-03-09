namespace Vexor.Abstractions;

public interface IEmbeddedTextGenerator
{
    Task<string> GenerateAsync(string modelPath, string prompt, CancellationToken cancellationToken = default);
}
