using System.Text;
using System.Text.Json;
using LowPressureZone.Core.Domain;

namespace LowPressureZone.Core.Application;

public class ApplicationError
{
    public string Source { get; }
    public string Message { get; }
    public Recoverability Recoverability { get; }
    public DomainResult<NoValue>? InnerDomainResult { get; internal init; }
    public Exception? InnerException { get; internal init; }

    internal ApplicationError(
        string source,
        string message,
        Recoverability recoverability)
    {
        Source = source;
        Message = message;
        Recoverability = recoverability;
    }

    public override string ToString()
    {
        var output = new StringBuilder($"Source: {Source}").AppendLine($"Message: {Message}")
                                                           .AppendLine($"Recoverability: {Recoverability}");
        if (InnerDomainResult is not null)
            output.AppendLine($"InnerDomainResult: {JsonSerializer.Serialize(InnerDomainResult.Errors)}");
        if (InnerException is not null)
            output.AppendLine($"InnerException: {InnerException}");
        return output.ToString();
    }
}

public static class ApplicationErrors
{
    public static ApplicationError ToApplicationError<T>(this DomainResult<NoValue> domainResult,
                                                         string source,
                                                         string message,
                                                         Recoverability recoverability) =>
        new(source, message, recoverability) { InnerDomainResult = domainResult };

    public static ApplicationError ToApplicationError(this Exception exception,
                                                      string source,
                                                      string message,
                                                      Recoverability recoverability) =>
        new(source, message, recoverability) { InnerException = exception };
}