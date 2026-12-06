using LowPressureZone.Core;
using LowPressureZone.Core.Application;
using LowPressureZone.Core.Domain;

namespace LowPressureZone.Infrastructure.Factories;

// ReSharper disable once UnusedTypeParameter
public interface IAppResultFactory<TSource>
{
    ApplicationResult<NoValue> Ok();
    ApplicationResult<T> Ok<T>(T value);
    ApplicationResult<NoValue> Err(Recoverability recoverability, string message);
    ApplicationResult<T> Err<T>(Recoverability recoverability, string message);

    ApplicationResult<T> FromDomainFailure<T, TDomain>(DomainResult<TDomain> domainResult,
                                                       Recoverability recoverability,
                                                       string message);

    ApplicationResult<T> FromException<T, TException>(TException exception,
                                                      Recoverability recoverability,
                                                      string? message = null)
        where TException : Exception;
}