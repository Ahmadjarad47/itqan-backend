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
        builder.ToTable("projects", Schemas.Organization, t =>
        {
            t.HasCheckConstraint("ck_projects_production_quantity", "production_quantity >= 1"); // P3
            t.HasCheckConstraint("ck_projects_status", $"status IN ({statuses})");
        });
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Code).HasMaxLength(Project.CodeMaxLength);
        builder.Property(p => p.Name).HasMaxLength(Project.NameMaxLength);
        builder.Property(p => p.Customer).HasMaxLength(Project.CustomerMaxLength);
        builder.Property(p => p.Status).HasConversion<KebabCaseEnumConverter<ProjectStatus>>().HasMaxLength(20);

        builder.HasIndex(p => p.Code).IsUnique(); // P2
        builder.HasIndex(p => p.ProgramId);

        // P4 is checked by the handler with an Arabic message; Restrict keeps the database honest too.
        builder.HasOne<Program>().WithMany().HasForeignKey(p => p.ProgramId).OnDelete(DeleteBehavior.Restrict);
    }
}
