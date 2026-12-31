namespace Authentication.Domain.Contracts.Security;

public interface IAccessRevocation
{
    // Invalida na hora os tokens já emitidos, que sem isso valeriam até expirar. Chamar depois de gravar no banco.
    Task RevokeAsync(params int[] userIds);
}
