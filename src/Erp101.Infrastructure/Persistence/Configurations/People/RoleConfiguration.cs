using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.People;

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        var known = string.Join(", ", Permissions.All.Select(p => $"'{p}'"));
        builder.ToTable("roles", Schemas.People, t =>
        {
            t.HasCheckConstraint("ck_roles_color", "color ~ '^#[0-9A-Fa-f]{6}$'");
            // Only the 20 known permissions can be stored.
            t.HasCheckConstraint("ck_roles_permissions_known", $"permissions <@ ARRAY[{known}]::text[]");
        });
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Name).HasMaxLength(Role.NameMaxLength);
        builder.Property(r => r.Description).HasMaxLength(Role.DescriptionMaxLength);
        builder.Property(r => r.Color).HasMaxLength(7);
        builder.HasIndex(r => r.Name).IsUnique(); // R7

        // At most one administrator role.
        builder.HasIndex(r => r.IsAdministrator).IsUnique().HasFilter("is_administrator");

        builder.Property(r => r.StoredPermissions).HasColumnName("permissions");
        builder.Ignore(r => r.EffectivePermissions);
    }
}
