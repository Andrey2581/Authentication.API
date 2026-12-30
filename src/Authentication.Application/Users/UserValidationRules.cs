using Authentication.Domain.Users;
using FluentValidation;

namespace Authentication.Application.Users;

public static class UserValidationRules
{
    public const int PasswordMaxLength = 128;

    public static void UserName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(User.NameMaxLength);

    public static void UserEmail<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().EmailAddress().MaximumLength(User.EmailMaxLength);

    public static void NewPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MinimumLength(8).MaximumLength(PasswordMaxLength);
}
