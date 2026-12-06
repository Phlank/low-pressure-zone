using FastEndpoints;
using LowPressureZone.Core.Application;
using LowPressureZone.Infrastructure.Messaging.Exceptions;

namespace LowPressureZone.Infrastructure.Messaging;

[RegisterService<IConsumerExceptionThrower>(LifeTime.Singleton)]
public class ConsumerExceptionThrower : IConsumerExceptionThrower
{
    public void ThrowIfMessagingError<T>(
        ApplicationResult<T> result)
    {
        if (result.IsSuccess) return;

        switch (result.Error.Recoverability)
        {
            case Recoverability.PossibleAtLaterTime:
                throw new RecoverableApplicationResultException(result.Error);
            case Recoverability.Unrecoverable:
                throw new UnrecoverableApplicationResultException(result.Error);
            case Recoverability.PossibleWithIntervention:
                throw new InterventionNeededApplicationResultException(result.Error);
            case Recoverability.Unnecessary:
            default:
                return;
        }
    }
}