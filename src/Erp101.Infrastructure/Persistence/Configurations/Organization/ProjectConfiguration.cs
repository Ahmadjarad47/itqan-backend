using Erp101.Domain.Organization;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Organization;

internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        var statuses = string.Join(", ", KebabCaseEnumConverter<ProjectStatus>.AllTexts.Select(s => $"'{s}'"));
        var kinds = string.Join(", ", KebabCaseEnumConverter<ProjectKind>.AllTexts.Select(s => $"'{s}'"));
        builder.ToTable("projects", Schemas.Organization, t =>
        {
            t.HasCheckConstraint("ck_projects_production_quantity", "production_quantity >= 1"); // P3
            t.HasCheckConstraint("ck_projects_status", $"status IN ({statuses})");
            t.HasCheckConstraint("ck_projects_kind", $"kind IN ({kinds})"); // spec 19, T1
        });
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Code).HasMaxLength(Project.CodeMaxLength);
        builder.Property(p => p.Name).HasMaxLength(Project.NameMaxLength);
        builder.Property(p => p.Customer).HasMaxLength(Project.CustomerMaxLength);
        builder.Property(p => p.Status).HasConversion<KebabCaseEnumConverter<ProjectStatus>>().HasMaxLength(20);

        builder.HasIndex(p => p.Code).IsUnique(); // P2
        builder.HasIndex(p => p.ProgramId);
        builder.Property(p => p.Kind).HasConversion<KebabCaseEnumConverter<ProjectKind>>().HasMaxLength(12).HasDefaultValue(ProjectKind.Template);
        builder.Ignore(p => p.IsTemplate);
        builder.HasIndex(p => p.Kind);
        builder.HasIndex(p => new { p.SourceProjectId, p.CopyNumber }).IsUnique(); // spec 19, T2
        // T6: deleting a template only clears the pointer of its copies.
        builder.HasOne<Project>().WithMany().HasForeignKey(p => p.SourceProjectId).OnDelete(DeleteBehavior.SetNull);

        // P4 is checked by the handler with an Arabic message; Restrict keeps the database honest too.
        builder.HasOne<Program>().WithMany().HasForeignKey(p => p.ProgramId).OnDelete(DeleteBehavior.Restrict);
    }
}
