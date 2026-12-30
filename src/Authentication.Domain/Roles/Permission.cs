using Authentication.Domain.SeedWorks;

namespace Authentication.Domain.Roles;

// O catálogo é fixo (criado por migration): cada código precisa existir também na API que o verifica.
public class Permission : EntityInt32, IAggregateRoot
{
    public string Code { get; private set; } = null!;
    public string Description { get; private set; } = null!;
}
