using Vexor.Domain.Intent;
using Vexor.Domain.Media;
using Vexor.Domain.Planning;
using Vexor.Validation;

namespace Vexor.Abstractions;

public interface IExecutionPlanComposer
{
    Task<ValidationResult<ExecutionPlan>> ComposeAsync(
        MediaIntent intent,
        MediaProfile? mediaProfile,
        CancellationToken cancellationToken = default);
}
