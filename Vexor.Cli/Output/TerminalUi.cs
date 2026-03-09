using System.Text.Json;
using Spectre.Console;
using Spectre.Console.Rendering;
using Vexor.Domain.Conversation;
using Vexor.Domain.Intent;
using Vexor.Domain.Media;
using Vexor.Domain.Planning;
using Vexor.IntentParsing;
using Vexor.Models;

namespace Vexor.Cli;

public static class TerminalUi
{
    private const string AccentPrimary = "deepskyblue1";
    private const string AccentSecondary = "springgreen3";
    private const string AccentWarm = "orange1";
    private const string Muted = "grey58";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private static int _stepCounter;

    public static void RenderBanner()
    {
        _stepCounter = 0;
        if (AnsiConsole.Profile.Capabilities.Interactive)
        {
            AnsiConsole.Clear();
            var palette = new[]
            {
                Color.Orange1,
                Color.Gold1,
                Color.DeepSkyBlue1,
                Color.SpringGreen3
            };

            AnsiConsole.Live(BuildBannerRenderable(palette[0]))
                .Start(context =>
                {
                    foreach (var color in palette)
                    {
                        context.UpdateTarget(BuildBannerRenderable(color));
                        Thread.Sleep(65);
                    }
                });
        }
        else
        {
            AnsiConsole.Write(BuildBannerRenderable(Color.Orange1));
        }

        AnsiConsole.WriteLine();
    }

    public static void ShowUsage(string usage)
    {
        AnsiConsole.Write(CreatePanel("How To Use", usage, Color.Grey));
    }

    public static void ShowShellIntro()
    {
        AnsiConsole.Write(new Rule($"[bold {AccentPrimary}]Interactive Mode[/]").RuleStyle(Style.Parse("grey35")));
        AnsiConsole.MarkupLine($"[{Muted}]Type your instruction and press Enter. Commands: [bold]help[/], [bold]exit[/], [bold]quit[/].[/]");
        AnsiConsole.WriteLine();
    }

    public static string AskShellInstruction()
    {
        return AnsiConsole.Prompt(
            new TextPrompt<string>($"[bold {AccentPrimary}]vexor>[/] ")
                .PromptStyle(Style.Parse(AccentSecondary))
                .AllowEmpty());
    }

    public static void ShowErrors(IEnumerable<string> errors, string title = "Error")
    {
        var body = string.Join(Environment.NewLine, errors.Select(error => $"- {error}"));
        AnsiConsole.Write(CreatePanel(title, body, Color.Red, true));
    }

    public static void ShowWarnings(IEnumerable<string> warnings, string title = "Warning")
    {
        var body = string.Join(Environment.NewLine, warnings.Select(warning => $"- {warning}"));
        AnsiConsole.Write(CreatePanel(title, body, Color.Yellow, true));
    }

    public static string AskClarification(ClarificationPrompt prompt)
    {
        if (prompt.Options.Count > 0)
        {
            AnsiConsole.Write(new Rule($"[bold {AccentPrimary}]Clarification[/]").RuleStyle(Style.Parse("grey35")));
            var options = new Table()
                .Border(TableBorder.Rounded)
                .BorderColor(Color.Grey)
                .Expand();

            options.AddColumn($"[bold {AccentPrimary}]Option[/]");
            options.AddColumn("[bold white]Value[/]");

            for (var index = 0; index < prompt.Options.Count; index++)
            {
                options.AddRow($"[bold]{index + 1}[/]", $"[white]{Markup.Escape(prompt.Options[index])}[/]");
            }

            AnsiConsole.Write(options);
            AnsiConsole.WriteLine();

            var pageSize = Math.Max(3, Math.Min(8, prompt.Options.Count));
            return AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title($"[bold {AccentPrimary}]? {Markup.Escape(prompt.Question)}[/]")
                    .HighlightStyle(Style.Parse("black on deepskyblue1"))
                    .PageSize(pageSize)
                    .MoreChoicesText("[grey](use as setas para navegar)[/]")
                    .AddChoices(prompt.Options));
        }

        AnsiConsole.MarkupLine($"[bold {AccentPrimary}]?[/] {Markup.Escape(prompt.Question)}");
        return AnsiConsole.Prompt(
            new TextPrompt<string>("[grey]>[/]")
                .PromptStyle(Style.Parse(AccentSecondary)));
    }

    public static async Task<T> RunStepAsync<T>(string message, Func<Task<T>> action)
    {
        var step = Interlocked.Increment(ref _stepCounter);
        var banner = $"[bold {AccentPrimary}]Step {step:00}[/] [grey]|[/] [white]{Markup.Escape(message)}[/]";
        T result = default!;

        await AnsiConsole.Status()
            .Spinner(Spinner.Known.BouncingBar)
            .SpinnerStyle(Style.Parse(step % 2 == 0 ? AccentSecondary : AccentPrimary))
            .StartAsync(banner, async _ =>
            {
                result = await action();
            });

        AnsiConsole.MarkupLine($"[green]done[/] [grey58]{Markup.Escape(message)}[/]");
        return result;
    }

    public static void ShowPlan(
        IntentParseResult parseResult,
        MediaIntent semanticIntent,
        MediaProfile? mediaProfile,
        ExecutionPlan executionPlan,
        BuiltCommand builtCommand)
    {
        var summary = new Table()
            .Border(TableBorder.Rounded)
            .BorderColor(Color.Grey)
            .Expand();

        summary.AddColumn($"[bold {AccentPrimary}]Field[/]");
        summary.AddColumn("[bold white]Value[/]");
        summary.AddRow("Parser", $"[white]{Markup.Escape(parseResult.ParserName)}[/] [grey58]({parseResult.Confidence:F2})[/]");
        summary.AddRow("Plan", $"[white]{Markup.Escape(executionPlan.Description)}[/]");
        summary.AddRow("Output", $"[white]{Markup.Escape(executionPlan.Output.Path ?? "(unresolved)")}[/]");
        summary.AddRow("Steps", $"[bold]{executionPlan.Steps.Count}[/]");
        summary.AddRow("Notes", $"[bold]{executionPlan.Notes.Count}[/]");

        AnsiConsole.Write(new Rule($"[bold {AccentWarm}]Execution Montage[/]").RuleStyle(Style.Parse("grey35")));
        AnsiConsole.Write(summary);
        AnsiConsole.WriteLine();
        AnsiConsole.Write(BuildPlanTree(executionPlan));
        AnsiConsole.WriteLine();
        AnsiConsole.Write(CreatePanel("Semantic Intent", JsonSerializer.Serialize(semanticIntent, JsonOptions), Color.SpringGreen3));

        if (mediaProfile is not null)
        {
            AnsiConsole.Write(CreatePanel("Media Profile", JsonSerializer.Serialize(mediaProfile, JsonOptions), Color.CadetBlue));
        }

        if (executionPlan.Notes.Count > 0)
        {
            AnsiConsole.Write(CreatePanel("Plan Notes", string.Join(Environment.NewLine, executionPlan.Notes.Select(note => $"- {note}")), Color.Yellow));
        }

        AnsiConsole.Write(CreatePanel("Execution Plan (Raw)", JsonSerializer.Serialize(executionPlan, JsonOptions), Color.Aqua));
        AnsiConsole.Write(CreatePanel("FFmpeg Command", builtCommand.DisplayCommand, Color.Yellow, true));
    }

    public static void ShowDryRunNotice()
    {
        AnsiConsole.Write(CreatePanel("Dry Run", "Dry run enabled. Command not executed.", Color.Orange1, true));
    }

    public static void ShowCancelled()
    {
        AnsiConsole.MarkupLine("[yellow]Execution cancelled by user.[/]");
    }

    public static void ShowExecutionSuccess()
    {
        AnsiConsole.Write(CreatePanel("Execution Complete", "FFmpeg finished successfully.", Color.Green, true));
    }

    public static void ShowExecutionOutput(CommandExecutionResult result)
    {
        if (!string.IsNullOrWhiteSpace(result.StandardOutput))
        {
            AnsiConsole.Write(CreatePanel("Output", result.StandardOutput.TrimEnd(), Color.Blue));
        }

        if (!result.Success && !string.IsNullOrWhiteSpace(result.StandardError))
        {
            AnsiConsole.Write(CreatePanel("FFmpeg Log", result.StandardError.TrimEnd(), Color.Orange3));
        }
    }

    public static bool ConfirmExecution()
    {
        var choice = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title($"[bold {AccentWarm}]Execute this command now?[/]")
                .HighlightStyle(Style.Parse("black on orange1"))
                .PageSize(3)
                .AddChoices("Yes, run it", "No, cancel"));

        return string.Equals(choice, "Yes, run it", StringComparison.Ordinal);
    }

    public static async Task<T> RunCommandAsync<T>(
        string message,
        TimeSpan? expectedDuration,
        Func<IProgress<CommandProgressUpdate>?, Task<T>> action)
    {
        if (expectedDuration is null || expectedDuration <= TimeSpan.Zero)
        {
            return await RunStepAsync(message, () => action(null));
        }

        T result = default!;

        await AnsiConsole.Progress()
            .AutoClear(false)
            .HideCompleted(false)
            .Columns(
            [
                new TaskDescriptionColumn(),
                new ProgressBarColumn(),
                new PercentageColumn(),
                new ElapsedTimeColumn(),
                new RemainingTimeColumn(),
                new SpinnerColumn()
            ])
            .StartAsync(async context =>
            {
                var task = context.AddTask($"[bold {AccentSecondary}]{Markup.Escape(message)}[/]", maxValue: 100d);
                var progress = new Progress<CommandProgressUpdate>(update =>
                {
                    if (update.Percentage.HasValue)
                    {
                        task.Value(update.Percentage.Value);
                    }

                    if (!string.IsNullOrWhiteSpace(update.StatusText))
                    {
                        task.Description = $"[bold {AccentSecondary}]{Markup.Escape(message)}[/] [grey58]{Markup.Escape(update.StatusText)}[/]";
                    }
                });

                result = await action(progress);
                task.Value(100d);
            });

        return result;
    }

    private static IRenderable BuildBannerRenderable(Color color)
    {
        var logo = new FigletText("Vexor")
            .Color(color)
            .Centered();

        return new Rows(
            logo,
            new Align(new Markup($"[{Muted}]Natural language FFmpeg, but with terminal swagger.[/]"), HorizontalAlignment.Center),
            new Rule($"[bold {AccentPrimary}]Pipeline Ready[/]").RuleStyle(Style.Parse("grey35")));
    }

    private static IRenderable BuildPlanTree(ExecutionPlan executionPlan)
    {
        var tree = new Tree($"[bold {AccentPrimary}]Build Timeline[/]")
        {
            Guide = TreeGuide.Line
        };

        foreach (var step in executionPlan.Steps.OrderBy(step => step.Order))
        {
            tree.AddNode(
                $"[bold {AccentSecondary}]{step.Order:00}[/] [white]{Markup.Escape(step.Title)}[/]{Environment.NewLine}[grey58]{Markup.Escape(step.Summary)}[/]");
        }

        return tree;
    }

    private static Panel CreatePanel(string title, string content, Color color, bool expand = false)
    {
        var panel = new Panel(new Text(content))
        {
            Header = new PanelHeader($"[bold]{Markup.Escape(title)}[/]"),
            Border = BoxBorder.Rounded
        };

        panel.BorderColor(color);
        panel.Expand = expand;
        return panel;
    }
}
