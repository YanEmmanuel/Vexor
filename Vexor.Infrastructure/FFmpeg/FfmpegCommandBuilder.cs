using System.Text;
using Vexor.Abstractions;
using Vexor.Domain.Planning;
using Vexor.Models;

namespace Vexor.Planning;

public sealed class FfmpegCommandBuilder : IFfmpegCommandBuilder
{
    public BuiltCommand Build(ExecutionPlan plan)
    {
        var arguments = new List<string>();
        arguments.AddRange(plan.GlobalOptions);

        foreach (var input in plan.Inputs)
        {
            arguments.AddRange(input.Options);
            arguments.Add("-i");
            arguments.Add(input.Path);
        }

        if (!string.IsNullOrWhiteSpace(plan.FilterComplex))
        {
            arguments.AddRange(["-filter_complex", plan.FilterComplex]);
        }

        if (plan.VideoFilters.Count > 0)
        {
            arguments.AddRange(["-vf", string.Join(',', plan.VideoFilters)]);
        }

        if (plan.AudioFilters.Count > 0)
        {
            arguments.AddRange(["-af", string.Join(',', plan.AudioFilters)]);
        }

        arguments.AddRange(plan.MapOptions);
        arguments.AddRange(plan.CodecOptions);
        arguments.AddRange(plan.OutputOptions);
        arguments.Add(plan.Output.Path!);

        return new BuiltCommand
        {
            FileName = plan.Executable,
            Arguments = arguments,
            DisplayCommand = BuildDisplayCommand(plan.Executable, arguments)
        };
    }

    private static string BuildDisplayCommand(string executable, IReadOnlyList<string> arguments)
    {
        var tokens = new List<string> { Quote(executable) };
        tokens.AddRange(arguments.Select(Quote));
        return string.Join(' ', tokens);
    }

    private static string Quote(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return "\"\"";
        }

        if (!token.Any(static c => char.IsWhiteSpace(c) || c is '"' or '\''))
        {
            return token;
        }

        var builder = new StringBuilder(token.Length + 2);
        builder.Append('"');

        foreach (var character in token)
        {
            if (character is '\\' or '"')
            {
                builder.Append('\\');
            }

            builder.Append(character);
        }

        builder.Append('"');
        return builder.ToString();
    }
}
