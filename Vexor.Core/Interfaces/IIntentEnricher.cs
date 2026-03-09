using Vexor.Domain.Intent;

namespace Vexor.Abstractions;

public interface IIntentEnricher
{
    MediaIntent Enrich(MediaIntent intent, string instruction, double confidence);
}
