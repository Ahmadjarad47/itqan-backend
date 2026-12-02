using Erp101.Domain.Bom;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Bom;

internal sealed class VersionLinkConfiguration : IEntityTypeConfiguration<VersionLink>
{
    public void Configure(EntityTypeBuilder<VersionLink> builder)
    {
        builder.ToTable("version_compatibility", Schemas.Bom);
        builder.HasKey(l => new { l.InfluencerVersionId, l.AffectedVersionId });
        builder.HasIndex(l => l.AffectedVersionId);
        builder.HasOne<NodeVersion>().WithMany().HasForeignKey(l => l.InfluencerVersionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<NodeVersion>().WithMany().HasForeignKey(l => l.AffectedVersionId).OnDelete(DeleteBehavior.Cascade);
    }
}
