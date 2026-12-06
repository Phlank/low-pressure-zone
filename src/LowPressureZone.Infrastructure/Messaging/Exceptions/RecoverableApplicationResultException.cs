using LowPressureZone.Core.Application;

namespace LowPressureZone.Infrastructure.Messaging.Exceptions;

public class RecoverableApplicationResultException(ApplicationError error) : Exception(error.ToString());