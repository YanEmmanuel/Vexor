using Vexor.Domain.Intent;
using Vexor.IntentParsing;

namespace Vexor.Abstractions;

public interface IIntentParser
{
    Task<IntentParseResult> ParseAsync(string instruction, CancellationToken cancellationToken = default);
}
