using Vexor.Abstractions;

namespace Vexor.Tests.TestDoubles;

internal sealed class StubEmbeddedTextGenerator : IEmbeddedTextGenerator
{
    private readonly string _response;

    public StubEmbeddedTextGenerator(string response)
    {
        _response = response;
    }

    public int CallCount { get; private set; }

    public Task<string> GenerateAsync(string modelPath, string prompt, CancellationToken cancellationToken = default)
    {
        CallCount++;
        return Task.FromResult(_response);
    }
}
