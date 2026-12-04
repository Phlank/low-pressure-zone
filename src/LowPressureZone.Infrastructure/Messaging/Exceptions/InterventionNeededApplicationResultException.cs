using LowPressureZone.Core.Application;

namespace LowPressureZone.Infrastructure.Messaging.Exceptions;

public class InterventionNeededApplicationResultException(ApplicationError error) : Exception(error.ToString());
