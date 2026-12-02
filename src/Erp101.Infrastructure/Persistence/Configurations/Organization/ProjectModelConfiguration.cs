using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Organization;

internal sealed class ProjectModelConfiguration : IEntityTypeConfiguration<ProjectModel>
{
    public void Configure(EntityTypeBuilder<ProjectModel> builder)
    {
        builder.ToTable("project_models", Schemas.Organization);
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Code).HasMaxLength(ProjectModel.CodeMaxLength);
        builder.Property(m => m.Name).HasMaxLength(ProjectModel.NameMaxLength);
        builder.Property(m => m.Description).HasMaxLength(ProjectModel.DescriptionMaxLength);
        builder.HasIndex(m => m.Code).IsUnique(); // P7
        builder.Property(m => m.ConfigurationKey).HasMaxLength(64);
        builder.HasIndex(m => m.ProjectId);
        builder.HasIndex(m => new { m.ProjectId, m.ConfigurationKey }).IsUnique(); // spec 13, C13: one configuration is one model

        // Deleting a project (only in planning, P6) takes its models and their units with it.
        builder.HasOne<Project>().WithMany().HasForeignKey(m => m.ProjectId).OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(m => m.Units).WithOne().HasForeignKey(u => u.ModelId).OnDelete(DeleteBehavior.Cascade); // P10
        builder.Navigation(m => m.Units).HasField("_units").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(m => m.Items).WithOne().HasForeignKey(i => i.ModelId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(m => m.Items).HasField("_items").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
