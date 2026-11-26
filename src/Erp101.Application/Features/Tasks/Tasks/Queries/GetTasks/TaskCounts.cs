namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetTasks;

/// <summary>Active (not archived) tasks per status, the overdue ones, and the archive's size.</summary>
public sealed record TaskCounts(int All, int Sent, int Accepted, int Rejected, int Active, int Completed, int Overdue, int Archived);
