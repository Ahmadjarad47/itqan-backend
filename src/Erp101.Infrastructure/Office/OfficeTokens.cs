using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Erp101.Application.Abstractions.Office;

namespace Erp101.Infrastructure.Office;

/// <summary>
/// O1, O2. Link tokens are <c>payload.signature</c> (HMAC-SHA256 over the payload) with a key derived from the OnlyOffice secret under a label of
/// their own, so they are unrelated to the users' JWTs. The editor config and the callback use OnlyOffice's own HS256 JWT with the secret itself.
/// HS256 is the only algorithm accepted: the token's own header is never trusted.
/// </summary>
public sealed class OfficeTokens(OfficeSettings settings, TimeProvider clock) : IOfficeTokens
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(10);

    private readonly byte[] _linkKey = HMACSHA256.HashData(Encoding.UTF8.GetBytes(settings.JwtSecret), "erp101/office/link-token/v1"u8);
    private readonly byte[] _jwtKey = Encoding.UTF8.GetBytes(settings.JwtSecret);

    public string Issue(Guid fileId, OfficePurpose purpose, Guid userId)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(new LinkPayload(fileId, purpose.ToString(), userId, clock.GetUtcNow().Add(Lifetime).ToUnixTimeSeconds()));
        return $"{Base64Url.EncodeToString(payload)}.{Base64Url.EncodeToString(HMACSHA256.HashData(_linkKey, payload))}";
    }

    public OfficeTokenClaims? Verify(string? token, Guid fileId, OfficePurpose purpose)
    {
        try
        {
            var parts = token?.Split('.');
            if (parts is not { Length: 2 })
            {
                return null;
            }

            var payload = Base64Url.DecodeFromChars(parts[0]);
            if (!CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(_linkKey, payload), Base64Url.DecodeFromChars(parts[1])))
            {
                return null;
            }

            var claims = JsonSerializer.Deserialize<LinkPayload>(payload);
            return claims is not null && claims.F == fileId && claims.P == purpose.ToString() && claims.E > clock.GetUtcNow().ToUnixTimeSeconds()
                ? new OfficeTokenClaims(claims.F, claims.U)
                : null;
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentException)
        {
            return null;
        }
    }

    public string SignEditorConfig(object config)
    {
        var header = Base64Url.EncodeToString("""{"alg":"HS256","typ":"JWT"}"""u8);
        var body = Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(config));
        var signature = HMACSHA256.HashData(_jwtKey, Encoding.ASCII.GetBytes($"{header}.{body}"));
        return $"{header}.{body}.{Base64Url.EncodeToString(signature)}";
    }

    public OfficeCallbackPayload? VerifyCallback(string? bodyToken, string? authorizationHeader)
    {
        // The body's token wins when there is one; otherwise the header "Bearer <jwt>".
        var jwt = !string.IsNullOrWhiteSpace(bodyToken)
            ? bodyToken
            : authorizationHeader is { } header && header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header[7..].Trim() : null;
        try
        {
            var parts = jwt?.Split('.');
            if (parts is not { Length: 3 })
            {
                return null;
            }

            var expected = HMACSHA256.HashData(_jwtKey, Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"));
            if (!CryptographicOperations.FixedTimeEquals(expected, Base64Url.DecodeFromChars(parts[2])))
            {
                return null;
            }

            using var document = JsonDocument.Parse(Base64Url.DecodeFromChars(parts[1]));
            var content = document.RootElement;
            if (content.ValueKind == JsonValueKind.Object && content.TryGetProperty("payload", out var nested) && nested.ValueKind == JsonValueKind.Object)
            {
                content = nested; // the header's token wraps the body under "payload"
            }

            if (content.ValueKind != JsonValueKind.Object || !content.TryGetProperty("status", out var status) || !status.TryGetInt32(out var code))
            {
                return null;
            }

            var url = content.TryGetProperty("url", out var u) && u.ValueKind == JsonValueKind.String ? u.GetString() : null;
            return new OfficeCallbackPayload(code, url);
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentException)
        {
            return null;
        }
    }

    private sealed record LinkPayload(Guid F, string P, Guid U, long E);
}
