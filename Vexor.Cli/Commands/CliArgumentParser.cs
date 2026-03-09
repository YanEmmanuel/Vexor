using Vexor.Validation;

namespace Vexor.Cli;

public static class CliArgumentParser
{
    public static ValidationResult<CliOptions> Parse(string[] args)
    {
        var instructionParts = new List<string>();
        var dryRun = false;
        var yes = false;
        var nonInteractive = false;
        var showHelp = false;
        var errors = new List<string>();

        foreach (var arg in args)
        {
            switch (arg)
            {
                case "--dry-run":
                    dryRun = true;
                    break;
                case "--yes":
                case "-y":
                    yes = true;
                    break;
                case "--non-interactive":
                    nonInteractive = true;
                    break;
                case "--help":
                case "-h":
                    showHelp = true;
                    break;
                default:
                    if (arg.StartsWith("-", StringComparison.Ordinal))
                    {
                        errors.Add($"Unknown option '{arg}'.");
                    }
                    else
                    {
                        instructionParts.Add(arg);
                    }

                    break;
            }
        }

        if (errors.Count > 0)
        {
            return ValidationResult<CliOptions>.Failure(errors);
        }

        if (showHelp)
        {
            return ValidationResult<CliOptions>.Success(new CliOptions
            {
                ShowHelp = true
            });
        }

        if (instructionParts.Count == 0)
        {
            return ValidationResult<CliOptions>.Success(new CliOptions
            {
                LaunchShell = true,
                DryRun = dryRun,
                Yes = yes,
                NonInteractive = nonInteractive
            });
        }

        return ValidationResult<CliOptions>.Success(new CliOptions
        {
            Instruction = string.Join(' ', instructionParts).Trim(),
            DryRun = dryRun,
            Yes = yes,
            NonInteractive = nonInteractive
        });
    }

    public static string GetUsage()
    {
        return """
               Usage:
                 vexor
                 vexor "<instruction>" [--dry-run] [--yes] [--non-interactive]

               Examples:
                 vexor "cut video.mp4 from 00:10 to 00:25 and make it vertical for TikTok"
                 vexor "extract audio from video.mp4 and convert it to mp3"
                 vexor "make video.mp4 smaller and compatible with WhatsApp" --dry-run
                 vexor "crop video.mp4 to 9:16 and keep quality balanced"

               Notes:
                 Running only `vexor` starts an interactive shell-like CLI.
                 Interactive mode can ask short clarification questions when required fields are missing.
                 Use --non-interactive to disable clarification prompts and fail fast instead.
                 Vexor prints the semantic intent, execution plan, and final ffmpeg command before execution.
                 Vexor includes an embedded local AI parser.
                 If the fallback model is missing, Vexor downloads it automatically on first use.
               """;
    }
}
