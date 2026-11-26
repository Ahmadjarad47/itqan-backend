namespace Erp101.Api.Endpoints.Tasks;

/// <summary>OpenAPI groups of part 07, as shown on /docs.</summary>
internal static class TasksTags
{
    public const string Tasks = "Tasks";
    public const string Chat = "Tasks: Chat";

    /// <summary>Policy for endpoints open to the assignee (tasks.own) and to managers (tasks.manage); the handler checks it is their task.</summary>
    public const string OwnOrManage = "tasks.own|tasks.manage";
}
