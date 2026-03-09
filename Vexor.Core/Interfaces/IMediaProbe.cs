using Vexor.Domain.Media;
using Vexor.Validation;

namespace Vexor.Abstractions;

public interface IMediaProbe
{
    Task<ValidationResult<MediaProbeResult>> ProbeAsync(
        string inputFile,
        CancellationToken cancellationToken = default);
}
