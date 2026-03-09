using Vexor.Domain.Intent;
using Vexor.Domain.Media;
using Vexor.Validation;

namespace Vexor.Abstractions;

public interface ICapabilityResolver
{
    ValidationResult<MediaProfile> Resolve(MediaIntent intent, MediaProbeResult? probeResult);
}
