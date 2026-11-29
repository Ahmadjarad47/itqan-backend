using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Authentication;

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens", Schemas.People);
        builder.HasKey(t => t.Id);
        builder.Property(t => t.TokenHash).HasMaxLength(64).ExcludeFromAudit();
        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.HasIndex(t => t.EmployeeId);
        builder.HasIndex(t => t.FamilyId);
        builder.Property(t => t.SecurityStamp).HasMaxLength(64).ExcludeFromAudit();
        builder.HasOne<Employee>().WithMany().HasForeignKey(t => t.EmployeeId).OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_refresh_tokens_employees_employee_id");
    }
}
