namespace Erp101.Api.Infrastructure;

/// <summary>
/// The <c>?view=</c> switch of the list endpoints that can return full records (spec 10 follow-up, "full lists in one call"):
/// <c>summary</c> (the default, the list row) or <c>full</c> (the same record <c>GET /{id}</c> returns, so the client needs no second call per row).
/// </summary>
public static class ListView
{
    public const string Summary = "summary";
    public const string Full = "full";

    /// <summary>True for <c>view=full</c>, false when it is missing or <c>summary</c>. Anything else is a 400 problem in <paramref name="problem"/>.</summary>
    public static bool IsFull(string? view, out IResult? problem)
    {
        problem = null;
        if (string.IsNullOrWhiteSpace(view) || string.Equals(view.Trim(), Summary, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.Equals(view.Trim(), Full, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        problem = Results.Problem(
            detail: $"قيمة view غير صالحة. القيم المسموحة: {Summary}، {Full}.",
            statusCode: StatusCodes.Status400BadRequest,
            extensions: new Dictionary<string, object?> { ["code"] = "Request.InvalidView" });
        return false;
    }
}
