namespace Erp101.Application.Abstractions.Office;

/// <summary>O1, O2: the tokens of the OnlyOffice integration. All are signed with a key derived from <c>OnlyOffice:JwtSecret</c>, never the users' own tokens.</summary>
public interface IOfficeTokens
{
    /// <summary>A link token for the document server, valid 10 hours, bound to the file, the purpose and the employee.</summary>
    string Issue(Guid fileId, OfficePurpose purpose, Guid userId);

    /// <summary>The claims when the token is genuine, unexpired and was issued for this file and purpose; otherwise null.</summary>
    OfficeTokenClaims? Verify(string? token, Guid fileId, OfficePurpose purpose);

    /// <summary>The editor config as an OnlyOffice JWT (HS256) — the document server only opens a config it can verify.</summary>
    string SignEditorConfig(object config);

    /// <summary>
    /// The callback's OnlyOffice JWT, from the body's <c>token</c> field or the <c>Authorization: Bearer</c> header. Null when neither is
    /// there or the signature is wrong; otherwise the signed content (not the unsigned body fields).
    /// </summary>
    OfficeCallbackPayload? VerifyCallback(string? bodyToken, string? authorizationHeader);
}
