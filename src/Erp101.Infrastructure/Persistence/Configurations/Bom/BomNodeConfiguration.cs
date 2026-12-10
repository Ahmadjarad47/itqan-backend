using Erp101.Infrastructure.Persistence.Configurations.CustomFields;
using Erp101.Domain.Bom;
using Erp101.Domain.Files;
using Erp101.Domain.Organization;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Bom;

internal sealed class BomNodeConfiguration : IEntityTypeConfiguration<BomNode>
{
    public void Configure(EntityTypeBuilder<BomNode> builder)
    {
        builder.ToTable("nodes", Schemas.Bom, t =>
        {
            t.HasCheckConstraint("ck_nodes_quantity", "quantity > 0"); // B6
            t.HasCheckConstraint("ck_nodes_purchase_unit_price", "purchase_unit_price IS NULL OR purchase_unit_price >= 0"); // B8
            t.HasCheckConstraint("ck_nodes_discipline", $"discipline IN ({Texts<Discipline>()})");
            t.HasCheckConstraint("ck_nodes_unit", $"unit IN ({Texts<UnitOfMeasure>()})");
            t.HasCheckConstraint("ck_nodes_variability", $"variability IS NULL OR variability IN ({Texts<NodeVariability>()})");
            t.HasCheckConstraint("ck_nodes_influence_role", $"influence_role IS NULL OR influence_role IN ({Texts<InfluenceRole>()})");
            t.HasCheckConstraint("ck_nodes_decision", $"decision IS NULL OR decision IN ({Texts<SourcingDecision>()})");
        });

        builder.HasKey(n => n.Id);
        builder.HasCustomFields();
        // Natural order in the database ("2.9" before "2.10"): the make pool is sorted and paged there (see NaturalCollation).
        builder.Property(n => n.Code).HasMaxLength(BomNode.CodeMaxLength).UseCollation(NaturalCollation.Name);
        builder.Property(n => n.Name).HasMaxLength(BomNode.NameMaxLength);
        builder.Property(n => n.Description).HasMaxLength(BomNode.DescriptionMaxLength);
        builder.Property(n => n.Quantity).HasPrecision(18, 4);
        builder.Property(n => n.PurchaseUnitPrice).HasPrecision(18, 4);
        builder.Property(n => n.Discipline).HasConversion<KebabCaseEnumConverter<Discipline>>().HasMaxLength(20);
        builder.Property(n => n.Unit).HasConversion<KebabCaseEnumConverter<UnitOfMeasure>>().HasMaxLength(10);
        builder.Property(n => n.Decision).HasConversion<KebabCaseEnumConverter<SourcingDecision>>().HasMaxLength(10);
        builder.Property(n => n.Variability).HasConversion<KebabCaseEnumConverter<NodeVariability>>().HasMaxLength(10);
        builder.Property(n => n.InfluenceRole).HasConversion<KebabCaseEnumConverter<InfluenceRole>>().HasMaxLength(12);
        builder.Property(n => n.VariabilityNote).HasMaxLength(BomNode.NoteMaxLength);
        builder.Property(n => n.Criteria).HasColumnName("variability_criteria").HasColumnType("text[]").HasConversion(
            c => c.Select(x => KebabCase.Of(x)).ToArray(),
            t => t.Select(x => KebabCase.Parse<VariabilityCriterion>(x)).ToList(),
            new ValueComparer<IReadOnlyList<VariabilityCriterion>>((a, b) => a!.SequenceEqual(b!), c => c.Aggregate(0, (h, x) => HashCode.Combine(h, x)), c => c.ToList()));
        builder.Ignore(n => n.IsRoot);
        builder.Ignore(n => n.IsVariable);
        // Spec 19, K1: a plain column. Its foreign key to node_versions (ON DELETE SET NULL) is added by the ProductionCopies migration only: a
        // node and its versions point at each other, which EF cannot order when both are inserted in one save.
        builder.Property(n => n.CurrentVersionId);

        builder.HasMany(n => n.Materials).WithOne().HasForeignKey(m => m.NodeId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(n => n.Materials).HasField("_materials").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(n => n.Code).IsUnique(); // B4
        builder.HasIndex(n => new { n.ProjectId, n.ParentId }); // building one project's tree

        // One root per project (B1): a partial unique index over the nodes without a parent.
        builder.HasIndex(n => n.ProjectId).IsUnique().HasFilter("parent_id IS NULL").HasDatabaseName("ux_nodes_project_root");

        // B11: the project's handler removes the nodes itself (for audit_log); the cascades keep the database honest.
        builder.HasOne<Project>().WithMany().HasForeignKey(n => n.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<BomNode>().WithMany().HasForeignKey(n => n.ParentId).OnDelete(DeleteBehavior.Cascade); // B3
        // Spec 10: the component's picture is an attachment row; losing the row clears the pointer.
        builder.HasOne<Attachment>().WithMany().HasForeignKey(n => n.ImageId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Employee>().WithMany().HasForeignKey(n => n.OwnerId).OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_nodes_employees_owner_id");
    }

    private static string Texts<TEnum>()
        where TEnum : struct, Enum =>
        string.Join(", ", KebabCaseEnumConverter<TEnum>.AllTexts.Select(s => $"'{s}'"));
}
