using Vexor.Domain.Conversation;
using Vexor.Domain.Intent;
using Vexor.Domain.Media;
using Vexor.Domain.Planning;
using Vexor.IntentParsing;
using Vexor.Models;

namespace Vexor.Application.Pipelines;

public sealed class ExecutionPipelineResult
{
    public bool IsSuccess => BuiltCommand is not null && Errors.Count == 0 && string.IsNullOrWhiteSpace(FailureTitle);

    public int ExitCode { get; init; }

    public string? FailureTitle { get; init; }

    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();

    public IntentParseResult? ParseResult { get; init; }

    public ConversationState? ConversationState { get; init; }

    public MediaIntent? Intent { get; init; }

    public MediaProfile? MediaProfile { get; init; }

    public ExecutionPlan? ExecutionPlan { get; init; }

    public BuiltCommand? BuiltCommand { get; init; }

    public static ExecutionPipelineResult Failure(
        int exitCode,
        string title,
        IEnumerable<string> errors,
        IntentParseResult? parseResult = null,
        ConversationState? conversationState = null,
        MediaIntent? intent = null,
        IEnumerable<string>? warnings = null)
    {
        return new ExecutionPipelineResult
        {
            ExitCode = exitCode,
            FailureTitle = title,
            Errors = errors.ToArray(),
            Warnings = warnings?.ToArray() ?? Array.Empty<string>(),
            ParseResult = parseResult,
            ConversationState = conversationState,
            Intent = intent
        };
    }

    public static ExecutionPipelineResult Success(
        IntentParseResult parseResult,
        ConversationState conversationState,
        MediaIntent intent,
        MediaProfile? mediaProfile,
        ExecutionPlan executionPlan,
        BuiltCommand builtCommand,
        IEnumerable<string>? warnings = null)
    {
        return new ExecutionPipelineResult
        {
            ParseResult = parseResult,
            ConversationState = conversationState,
            Intent = intent,
            MediaProfile = mediaProfile,
            ExecutionPlan = executionPlan,
            BuiltCommand = builtCommand,
            Warnings = warnings?.ToArray() ?? Array.Empty<string>()
        };
    }
}
