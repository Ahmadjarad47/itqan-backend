using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.People;

internal sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("employees", Schemas.People);

        builder.Property(e => e.Name).HasMaxLength(Employee.NameMaxLength);
        builder.Property(e => e.Title).HasMaxLength(Employee.TitleMaxLength);
        builder.Property(e => e.Version).IsRowVersion();

        // R6: one employee per email (Identity's own index is not unique).
        builder.HasIndex(e => e.NormalizedEmail).IsUnique().HasDatabaseName("ix_employees_normalized_email");
        builder.HasIndex(e => e.NormalizedUserName).IsUnique().HasDatabaseName("ix_employees_normalized_user_name");
        builder.HasIndex(e => new { e.RoleId, e.IsActive });
        builder.HasIndex(e => e.DepartmentId);

        builder.HasOne<Department>().WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Role>().WithMany().HasForeignKey(e => e.RoleId).OnDelete(DeleteBehavior.Restrict);

        // Secrets never reach audit_log.
        builder.Property(e => e.PasswordHash).ExcludeFromAudit();
        builder.Property(e => e.SecurityStamp).ExcludeFromAudit();

        // Identity columns we don't use.
        builder.Ignore(e => e.PhoneNumber);
        builder.Ignore(e => e.PhoneNumberConfirmed);
        builder.Ignore(e => e.TwoFactorEnabled);
    }
}
