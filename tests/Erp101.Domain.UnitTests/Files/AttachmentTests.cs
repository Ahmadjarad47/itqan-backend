using Erp101.Domain.Files;
using Erp101.Domain.Procurement;

namespace Erp101.Domain.UnitTests.Files;

public sealed class AttachmentTests
{
    private static readonly Guid Owner = Guid.CreateVersion7();

    private static Domain.Common.Result<Attachment> Make(
        string name = "plan.pdf", AttachmentKind kind = AttachmentKind.Document, AttachmentOwnerType owner = AttachmentOwnerType.BomNode,
        PurchaseStageKey? stage = null, long size = 1000, long max = 5000) =>
        Attachment.Create(owner, Owner, stage, kind, name, "application/pdf", size, max, Guid.CreateVersion7());

    [Fact]
    public void A_file_gets_a_storage_key_without_its_name_A3()
    {
        var attachment = Make("رسم القاعدة.pdf").Value;

        Assert.Equal("رسم القاعدة.pdf", attachment.FileName);
        Assert.Equal($"bom-node/{Owner}/{attachment.Id}", attachment.StorageKey);
        Assert.DoesNotContain("pdf", attachment.StorageKey);
    }

    [Theory]
    [InlineData(AttachmentKind.Drawing2d, "a.pdf", true)]
    [InlineData(AttachmentKind.Drawing2d, "a.DXF", true)]
    [InlineData(AttachmentKind.Drawing2d, "a.step", false)]
    [InlineData(AttachmentKind.Model3d, "part.STEP", true)]
    [InlineData(AttachmentKind.Model3d, "part.sldprt", true)]
    [InlineData(AttachmentKind.Model3d, "part.pdf", false)]
    [InlineData(AttachmentKind.Quality, "form.xlsx", true)]
    [InlineData(AttachmentKind.Quality, "photo.png", false)]
    [InlineData(AttachmentKind.Document, "photo.jpg", true)]
    [InlineData(AttachmentKind.Document, "tool.exe", false)]
    [InlineData(AttachmentKind.Document, "noextension", false)]
    public void The_extension_must_suit_the_kind_A1(AttachmentKind kind, string name, bool allowed)
    {
        var made = Make(name, kind);

        Assert.Equal(allowed, made.IsSuccess);
        if (!allowed)
        {
            Assert.Equal("File.ExtensionNotAllowed", made.Error.Code);
        }
    }

    [Fact]
    public void Only_components_use_the_kinds_other_than_document_A1()
    {
        Assert.True(Make("a.pdf", AttachmentKind.Quality, AttachmentOwnerType.BomNode).IsSuccess);
        Assert.Equal("File.KindNotAllowed", Make("a.pdf", AttachmentKind.Quality, AttachmentOwnerType.Material).Error.Code);
        Assert.Equal("File.KindNotAllowed", Make("a.pdf", AttachmentKind.Drawing2d, AttachmentOwnerType.Task).Error.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a/b.pdf")]
    [InlineData("a\\b.pdf")]
    [InlineData("..")]
    public void Unsafe_names_are_refused_A2(string name)
    {
        Assert.Equal("File.InvalidName", Make(name).Error.Code);
    }

    [Fact]
    public void A_name_over_the_limit_is_refused_A2()
    {
        Assert.True(Make(new string('x', 196) + ".pdf").IsSuccess);
        Assert.Equal("File.InvalidName", Make(new string('x', 197) + ".pdf").Error.Code);
    }

    [Fact]
    public void Size_must_be_positive_and_within_the_limit_A2()
    {
        Assert.Equal("File.Empty", Make(size: 0).Error.Code);
        Assert.True(Make(size: 5000).IsSuccess);
        Assert.Equal("File.TooLarge", Make(size: 5001).Error.Code);
    }

    [Fact]
    public void Purchase_attachments_name_their_stage_and_the_others_have_none_A3()
    {
        Assert.True(Make(owner: AttachmentOwnerType.Purchase, stage: PurchaseStageKey.RfqSent).IsSuccess);
        Assert.Equal("File.InvalidStage", Make(owner: AttachmentOwnerType.Purchase).Error.Code);
        Assert.Equal("File.InvalidStage", Make(owner: AttachmentOwnerType.Material, stage: PurchaseStageKey.RfqSent).Error.Code);
    }

    [Fact]
    public void A_blank_content_type_becomes_a_generic_one()
    {
        var attachment = Attachment.Create(AttachmentOwnerType.Task, Owner, null, AttachmentKind.Document, "a.zip", " ", 10, 100, null).Value;

        Assert.Equal("application/octet-stream", attachment.ContentType);
    }
}
