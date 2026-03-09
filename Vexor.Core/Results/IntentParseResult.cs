using Vexor.Domain.Intent;

namespace Vexor.IntentParsing;

public sealed class IntentParseResult
{
    public bool IsSuccess { get; init; }

    public MediaIntent? Intent { get; init; }

    public double Confidence { get; init; }

    public string ParserName { get; init; } = string.Empty;

    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    public static IntentParseResult Success(MediaIntent intent, double confidence, string parserName)
    {
        return new IntentParseResult
        {
            IsSuccess = true,
            Intent = intent,
            Confidence = confidence,
            ParserName = parserName
        };
    }

    public static IntentParseResult Failure(IEnumerable<string> errors)
    {
        return new IntentParseResult
        {
            Errors = errors.ToArray()
        };
    }

    public static IntentParseResult Failure(params string[] errors)
    {
        return Failure((IEnumerable<string>)errors);
    }
}
