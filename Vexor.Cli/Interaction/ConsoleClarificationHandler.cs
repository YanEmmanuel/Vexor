using Vexor.Domain.Conversation;

namespace Vexor.Cli.Interaction;

public static class ConsoleClarificationHandler
{
    public static Task<string> ResolveAsync(
        ClarificationPrompt prompt,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(TerminalUi.AskClarification(prompt));
    }

    public static Task ReportFailureAsync(
        string title,
        IReadOnlyList<string> errors,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        TerminalUi.ShowErrors(errors, title);
        return Task.CompletedTask;
    }
}
