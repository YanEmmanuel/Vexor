using Vexor.Abstractions;
using Vexor.Domain.Intent;

namespace Vexor.IntentParsing;

public sealed class RuleBasedIntentParser : IIntentParser
{
    public Task<IntentParseResult> ParseAsync(string instruction, CancellationToken cancellationToken = default)
    {
        var normalized = instruction.Trim();
        var intent = SemanticIntentHeuristics.BuildHeuristicIntent(normalized);

        if (intent.Goals.Count == 0 && intent.Constraints.Count == 0 && intent.Preferences.Count == 0)
        {
            return Task.FromResult(IntentParseResult.Failure(["Rule-based parser did not match the instruction."]));
        }

        var confidence = CalculateConfidence(intent, normalized);

        return Task.FromResult(IntentParseResult.Success(intent, confidence, nameof(RuleBasedIntentParser)));
    }

    private static double CalculateConfidence(MediaIntent intent, string instruction)
    {
        var confidence = 0.70d;
        confidence += Math.Min(intent.Goals.Count, 3) * 0.08d;
        confidence += intent.Constraints.Count * 0.03d;
        confidence += intent.Preferences.Count * 0.03d;
        confidence += string.IsNullOrWhiteSpace(intent.InputPath) ? 0d : 0.05d;
        confidence += SemanticIntentHeuristics.HasParserSignals(instruction) ? 0.03d : 0d;
        return Math.Min(confidence, 0.96d);
    }
}
