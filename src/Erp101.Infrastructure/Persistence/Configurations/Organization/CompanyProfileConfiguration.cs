using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Organization;

internal sealed class CompanyProfileConfiguration : IEntityTypeConfiguration<CompanyProfile>
{
    public void Configure(EntityTypeBuilder<CompanyProfile> builder)
    {
        // One row only: the key is fixed (CompanyProfile.SingletonId).
        builder.ToTable("company_profile", Schemas.Organization, t =>
            t.HasCheckConstraint("ck_company_profile_single_row", $"id = '{CompanyProfile.SingletonId}'"));
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Code).HasMaxLength(CompanyProfile.CodeMaxLength);
        builder.Property(c => c.Name).HasMaxLength(CompanyProfile.NameMaxLength);
    }
}
