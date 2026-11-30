using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Diagnostics;

namespace Source191.Cader.Application.Actions;

/// <summary>Saves a session's description, or forgets it; a refused write is the dispatcher's to report.</summary>
public sealed class DescribeSessionHandler(ISessionDescriptions descriptions, TimeProvider clock) : IEffectHandler<DescribeSession>
{
    public async Task<Outcome> HandleAsync(DescribeSession effect, CancellationToken cancellationToken)
    {
        switch (effect.Description)
        {
            case OptionalDescription.Given given:
                await descriptions.WriteDescriptionAsync(new DescribedSession(effect.Job, given.Description, clock.GetUtcNow()));
                return new DescribeSessionOutcome.Described(effect.Name);
            case OptionalDescription.None:
                await descriptions.ForgetDescriptionAsync(effect.Job);
                return new DescribeSessionOutcome.Removed(effect.Name);
            default:
                throw new UnreachableException();
        }
    }
}