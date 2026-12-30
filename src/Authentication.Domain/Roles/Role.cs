using Authentication.Domain.SeedWorks;

namespace Authentication.Domain.Roles;

public class Role : EntityInt32, IAggregateRoot
{
    public const int NameMaxLength = 100;
    public const int AdministratorId = 1;

    public string Name { get; private set; }

    // O administrador recebe todas as permissões, inclusive as criadas no futuro.
    public bool IsAdministrator { get; private set; }
    public List<Permission> Permissions { get; private set; } = [];

    public Role(string name)
    {
        Name = name.Trim();
    }

    public void Update(string name, IEnumerable<Permission> permissions)
    {
        Name = name.Trim();
        SetPermissions(permissions);
    }

    public void SetPermissions(IEnumerable<Permission> permissions)
    {
        Permissions.Clear();
        Permissions.AddRange(permissions);
    }
}
