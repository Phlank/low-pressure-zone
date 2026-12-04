using LowPressureZone.Core.Domain;

namespace LowPressureZone.Core.Application;

public class ApplicationResult<T> : Result<T, ApplicationError>
{
    internal ApplicationResult(T? value, ApplicationError? error) : base(value, error)
    {
    }
}

public static class ApplicationResults
{
    public static ApplicationResult<NoValue> Ok() => new(NoValue.Instance, null);

    public static ApplicationResult<NoValue> Err(string source, string message, Recoverability recoverability) =>
        new(default, new ApplicationError(source, message, recoverability));

    public static ApplicationResult<T> Ok<T>(T value) => new(value, null);

    public static ApplicationResult<T> Err<T>(string source, string message, Recoverability recoverability) =>
        new(default, new ApplicationError(source, message, recoverability));

    public static ApplicationResult<T> ToApplicationFailure<T, TDomain>(this DomainResult<TDomain> domainResult,
                                                                        string source,
                                                                        string message,
                                                                        Recoverability recoverability)
    {
        if (domainResult.IsSuccess)
            throw new ArgumentException("Successful domain result cannot be used in an application failure",
                                        nameof(domainResult));

        return new(default,
                   new ApplicationError(source, message, recoverability)
                   {
                       InnerDomainResult = domainResult.ToNoValue()
                   });
    }

    public static ApplicationResult<T> ToApplicationFailure<T>(this Exception exception,
                                                               string source,
                                                               string message,
                                                               Recoverability recoverability) =>
        new(default,
            new ApplicationError(source, message, recoverability)
            {
                InnerException = exception
            });

    public static Func<string, Recoverability, ApplicationResult<T>> FailureFactory<T>(string source) =>
        (message, recoverability) => new(default, new ApplicationError(source, message, recoverability));
}