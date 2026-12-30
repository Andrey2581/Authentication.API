using FluentResults;

namespace Authentication.Domain.Errors;

public class ConflictError(string message) : Error(message);
