using FluentResults;

namespace Authentication.Domain.Errors;

public class UnauthorizedError(string message) : Error(message);
