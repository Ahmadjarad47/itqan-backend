namespace Erp101.Application.Features.Organization.Projects.Queries.GetProjectCards;

/// <summary>How many projects there are in all, under no program, and under each program.</summary>
public sealed record ProjectCardCounts(int All, int WithoutProgram, IReadOnlyList<ProgramProjectCount> Programs);
