namespace LowPressureZone.Core.Application;

/// <summary>
/// Indicates the recoverability of an error. This can be used to determine how to handle the error to successfully
/// recover from it. For example, if the error is unrecoverable, the system may choose to log the error and halt
/// processing. If the error is recoverable with intervention, the system may notify the admin.
/// </summary>
public enum Recoverability
{
    Unnecessary,
    Unrecoverable,
    PossibleAtLaterTime,
    PossibleWithIntervention
}