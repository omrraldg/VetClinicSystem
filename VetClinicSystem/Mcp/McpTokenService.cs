using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace VetClinicSystem.Mcp;

public record McpTokenPayload(string UserId, string Email, List<string> Roles);

// ASP.NET Core DataProtection ile kullanıcıya özel, imzalı ve süreli MCP Bearer Token üretir/doğrular
public class McpTokenService
{
    private readonly ITimeLimitedDataProtector _protector;

    public McpTokenService(IDataProtectionProvider provider)
    {
        _protector = provider
            .CreateProtector("VetClinicSystem.McpAccessToken.v1")
            .ToTimeLimitedDataProtector();
    }

    public string GenerateToken(string userId, string email, IEnumerable<string> roles, TimeSpan? lifetime = null)
    {
        var payload = new McpTokenPayload(userId, email, roles.ToList());
        var json = JsonSerializer.Serialize(payload);
        return _protector.Protect(json, lifetime ?? TimeSpan.FromDays(7));
    }

    public McpTokenPayload? ValidateToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        try
        {
            var json = _protector.Unprotect(token);
            return JsonSerializer.Deserialize<McpTokenPayload>(json);
        }
        catch
        {
            // Süresi dolmuş veya geçersiz token
            return null;
        }
    }
}
