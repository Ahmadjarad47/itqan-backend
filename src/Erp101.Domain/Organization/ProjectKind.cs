namespace Erp101.Domain.Organization;

/// <summary>Spec 19, T1: a project is a template (what the projects page lists) or a production copy of one. Sent as kebab-case text.</summary>
public enum ProjectKind
{
    Template = 0,

    Production = 1,
}
