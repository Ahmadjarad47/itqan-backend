namespace Erp101.Api.Endpoints.Organization.ProjectModels.CreateProjectModel;

/// <summary>Without <see cref="Code"/>, the server suggests &lt;project code&gt;.&lt;n&gt;.</summary>
public sealed record CreateProjectModelRequest(string? Code, string Name, string Description);
