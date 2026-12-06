using LowPressureZone.Core;
using LowPressureZone.Core.Application;
using LowPressureZone.Core.Domain;

namespace LowPressureZone.Infrastructure.Factories;

public class AppResultFactory<TSource> : IAppResultFactory<TSource>
{
    public ApplicationResult<NoValue> Ok() => ApplicationResults.Ok();
    public ApplicationResult<T> Ok<T>(T value) => ApplicationResults.Ok(value);

    public ApplicationResult<NoValue> Err(Recoverability recoverability, string message) =>
        ApplicationResults.Err(typeof(TSource).Name, message, recoverability);

    public ApplicationResult<T> Err<T>(Recoverability recoverability, string message) =>
        ApplicationResults.Err<T>(typeof(TSource).Name, message, recoverability);

    public ApplicationResult<T> FromDomainFailure<T, TDomain>(DomainResult<TDomain> domainResult,
                                                              Recoverability recoverability,
                                                              string message)
    {
        if (domainResult.IsSuccess)
            throw new ArgumentException("Successful domain result cannot be used in an application failure",
                                        nameof(domainResult));

        return domainResult.ToApplicationFailure<T, TDomain>(typeof(TSource).Name, message, recoverability);
    }

    public ApplicationResult<T> FromException<T, TException>(TException exception,
                                                             Recoverability recoverability,
                                                             string? message = null) where TException : Exception =>
        exception.ToApplicationFailure<T>(typeof(TSource).Name, message ?? exception.Message, recoverability);
}