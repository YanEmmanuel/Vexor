using Vexor.Domain.Planning;
using Vexor.Models;

namespace Vexor.Abstractions;

public interface IFfmpegCommandBuilder
{
    BuiltCommand Build(ExecutionPlan plan);
}
