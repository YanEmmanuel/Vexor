using Vexor.Domain.Intent;
using Vexor.Validation;

namespace Vexor.Abstractions;

public interface IIntentValidator
{
    ValidationResult<MediaIntent> ValidateSemanticViability(MediaIntent intent);

    ValidationResult<MediaIntent> ValidateExecutionReadiness(MediaIntent intent);

    ValidationResult<MediaIntent> Validate(MediaIntent intent);
}
