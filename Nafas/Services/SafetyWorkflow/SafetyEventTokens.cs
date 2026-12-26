using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace Nafas.Services.SafetyWorkflow;

public sealed class SafetyEventTokens(IDataProtectionProvider provider)
{
    private readonly ITimeLimitedDataProtector protector = provider.CreateProtector("Nafas.Safety.Event.v1").ToTimeLimitedDataProtector();
    private sealed record EventData(Guid Id, int UserId, string Source, string Digest);
    private static string Digest(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    public string Issue(int userId, string source, string text) =>
        protector.Protect(JsonSerializer.Serialize(new EventData(Guid.NewGuid(), userId, source, Digest(text))), TimeSpan.FromMinutes(10));
    public Guid? Validate(string token, int userId, string source, string text)
    {
        if (token.Length > 4096) return null;
        try
        {
            var e = JsonSerializer.Deserialize<EventData>(protector.Unprotect(token, out _));
            return e is not null && e.Id != Guid.Empty && e.UserId == userId && e.Source == source &&
                CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(e.Digest), Encoding.ASCII.GetBytes(Digest(text))) ? e.Id : null;
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException or JsonException or ArgumentException) { return null; }
    }
}
