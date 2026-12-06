using LowPressureZone.Core.Application;

namespace LowPressureZone.Infrastructure.Messaging;

public interface IConsumerExceptionThrower
{
    void ThrowIfMessagingError<T>(
        ApplicationResult<T> result);
}