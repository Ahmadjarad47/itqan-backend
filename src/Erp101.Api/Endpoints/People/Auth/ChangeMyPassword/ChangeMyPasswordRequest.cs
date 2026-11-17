namespace Erp101.Api.Endpoints.People.Auth.ChangeMyPassword;

public sealed record ChangeMyPasswordRequest(string CurrentPassword, string NewPassword);
