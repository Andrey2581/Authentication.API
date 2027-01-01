namespace Authentication.Domain.AccessLogs;

public record AccessOrigin(string? IpAddress = null, string? UserAgent = null);
