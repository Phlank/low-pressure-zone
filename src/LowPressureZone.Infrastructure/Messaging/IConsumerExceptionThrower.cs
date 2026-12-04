using LowPressureZone.Core.Application;

namespace LowPressureZone.Infrastructure.Messaging;

public interface IConsumerExceptionThrower
{
    void ThrowIfMessageError<T>(
        ApplicationResult<T> result);
}