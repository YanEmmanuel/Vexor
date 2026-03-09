using Vexor.Abstractions;

namespace Vexor.IntentParsing;

public sealed class HybridIntentParser : IIntentParser
{
    private readonly IIntentParser _ruleBasedParser;
    private readonly IIntentParser _embeddedLlmParser;
    private readonly double _ruleConfidenceThreshold;

    public HybridIntentParser(
        IIntentParser ruleBasedParser,
        IIntentParser embeddedLlmParser,
        double ruleConfidenceThreshold = 0.88d)
    {
        _ruleBasedParser = ruleBasedParser;
        _embeddedLlmParser = embeddedLlmParser;
        _ruleConfidenceThreshold = ruleConfidenceThreshold;
    }

    public async Task<IntentParseResult> ParseAsync(string instruction, CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();
        IntentParseResult? ruleFallback = null;

        var ruleResult = await _ruleBasedParser.ParseAsync(instruction, cancellationToken);

        if (ruleResult.IsSuccess && ruleResult.Intent?.Goals.Count > 0)
        {
            if (ruleResult.Confidence >= _ruleConfidenceThreshold)
            {
                return ruleResult;
            }

            ruleFallback = ruleResult;
            errors.Add($"Rule-based parser returned a low-confidence semantic parse ({ruleResult.Confidence:F2}). Trying embedded AI parser.");
        }
        else if (ruleResult.Errors.Count > 0)
        {
            errors.AddRange(ruleResult.Errors);
        }

        var llmResult = await _embeddedLlmParser.ParseAsync(instruction, cancellationToken);

        if (llmResult.IsSuccess && llmResult.Intent?.Goals.Count > 0)
        {
            return llmResult;
        }

        if (llmResult.Errors.Count > 0)
        {
            errors.AddRange(llmResult.Errors);
        }

        if (ruleFallback is not null)
        {
            return ruleFallback;
        }

        return IntentParseResult.Failure(errors.Count > 0
            ? errors
            : ["Unable to understand the instruction."]);
    }
}
