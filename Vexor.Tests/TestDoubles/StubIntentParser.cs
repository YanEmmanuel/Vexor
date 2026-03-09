using Vexor.Abstractions;
using Vexor.IntentParsing;

namespace Vexor.Tests.TestDoubles;

internal sealed class StubIntentParser : IIntentParser
{
    private readonly IntentParseResult _result;

    public StubIntentParser(IntentParseResult result)
    {
        _result = result;
    }

    public int CallCount { get; private set; }

    public Task<IntentParseResult> ParseAsync(string instruction, CancellationToken cancellationToken = default)
    {
        CallCount++;
        return Task.FromResult(_result);
    }
}
