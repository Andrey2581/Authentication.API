namespace Authentication.Domain.Contracts.Security;

public interface ILoginAttempts
{
    // Conta a tentativa antes de saber se a senha está certa, para que tentativas simultâneas não passem do limite.
    Task<LoginAttempt> RegisterAsync(int userId);

    Task ClearAsync(int userId);
}

// IsLast: esta tentativa ainda vale, mas se errar a conta fica bloqueada.
public record LoginAttempt(bool IsBlocked, bool IsLast);
