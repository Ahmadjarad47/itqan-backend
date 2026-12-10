using Erp101.Domain.Files;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Files;

internal sealed class FileTypeRuleConfiguration : IEntityTypeConfiguration<FileTypeRule>
{
    public void Configure(EntityTypeBuilder<FileTypeRule> builder)
    {
        var kinds = string.Join(", ", KebabCaseEnumConverter<AttachmentKind>.AllTexts.Where(t => t != "image").Select(s => $"'{s}'"));
        builder.ToTable("file_type_rules", Schemas.Files, t => t.HasCheckConstraint("ck_file_type_rules_kind", $"kind IN ({kinds})"));

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Kind).HasConversion<KebabCaseEnumConverter<AttachmentKind>>().HasMaxLength(20);
        builder.Property(r => r.Extensions).HasColumnType("text[]").HasConversion(
            e => e.ToArray(),
            t => t.ToList(),
            new ValueComparer<IReadOnlyList<string>>((a, b) => a!.SequenceEqual(b!), c => c.Aggregate(0, (h, x) => HashCode.Combine(h, x)), c => c.ToList()));

        builder.HasIndex(r => r.Kind).IsUnique();
    }
}
