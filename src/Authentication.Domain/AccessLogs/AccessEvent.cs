using System.Text.Json.Serialization;

namespace Authentication.Domain.AccessLogs;

[JsonConverter(typeof(JsonStringEnumConverter<AccessEvent>))]
public enum AccessEvent
{
    Login = 1,
    Failed = 2,
    Blocked = 3,
    Logout = 4
}
