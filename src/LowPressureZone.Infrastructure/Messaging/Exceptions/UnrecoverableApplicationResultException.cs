using LowPressureZone.Core.Application;

namespace LowPressureZone.Infrastructure.Messaging.Exceptions;

public class UnrecoverableApplicationResultException(ApplicationError error) : Exception(error.ToString());
