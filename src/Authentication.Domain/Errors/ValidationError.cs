using FluentResults;

namespace Authentication.Domain.Errors;

public class ValidationError(string propertyName, string message) : Error(message)
{
    public string PropertyName { get; } = propertyName;
}
