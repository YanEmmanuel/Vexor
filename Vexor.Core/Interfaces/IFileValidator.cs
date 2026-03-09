using Vexor.Domain.Intent;
using Vexor.Validation;

namespace Vexor.Abstractions;

public interface IFileValidator
{
    ValidationResult<MediaIntent> Validate(MediaIntent intent);
}
