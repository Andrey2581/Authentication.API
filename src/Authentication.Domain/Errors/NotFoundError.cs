using FluentResults;

namespace Authentication.Domain.Errors;

public class NotFoundError(string message) : Error(message);
