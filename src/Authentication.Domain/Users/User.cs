using Authentication.Domain.Roles;
using Authentication.Domain.SeedWorks;

namespace Authentication.Domain.Users;

public class User : EntityInt32, IAggregateRoot
{
    public const int NameMaxLength = 150;
    public const int EmailMaxLength = 254;

    public string Name { get; private set; }
    public string Email { get; private set; }
    public string PasswordHash { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;
    public List<Role> Roles { get; private set; } = [];

    public bool IsAdministrator => Roles.Any(r => r.IsAdministrator);

    public User(string name, string email)
    {
        Name = name.Trim();
        Email = NormalizeEmail(email);
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public void Update(string name, string email)
    {
        Name = name.Trim();
        Email = NormalizeEmail(email);
    }

    public void SetRoles(IEnumerable<Role> roles)
    {
        Roles.Clear();
        Roles.AddRange(roles);
    }

    public void SetPasswordHash(string passwordHash)
    {
        PasswordHash = passwordHash;
    }

    public void ChangeStatus(bool isActive)
    {
        IsActive = isActive;
    }
}
