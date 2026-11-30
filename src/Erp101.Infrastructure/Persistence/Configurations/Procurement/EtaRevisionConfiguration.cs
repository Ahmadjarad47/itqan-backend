using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Procurement;

internal sealed class EtaRevisionConfiguration : IEntityTypeConfiguration<EtaRevision>
{
    public void Configure(EntityTypeBuilder<EtaRevision> builder)
    {
        builder.ToTable("eta_revisions", Schemas.Procurement);
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Reason).HasMaxLength(EtaRevision.ReasonMaxLength);
        builder.HasIndex(r => r.RequestId);
    }
}
