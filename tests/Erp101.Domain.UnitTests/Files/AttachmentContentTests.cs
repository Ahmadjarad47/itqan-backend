using Erp101.Domain.Files;

namespace Erp101.Domain.UnitTests.Files;

/// <summary>Spec 18 V1 (the DXF copy) and O2, O3 (an edited file replaces the stored one).</summary>
public sealed class AttachmentContentTests
{
    private static readonly Guid Owner = Guid.CreateVersion7();
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);

    private static Attachment Make(string name = "plan.dwg", long size = 1000) =>
        Attachment.Create(AttachmentOwnerType.BomNode, Owner, null, name.EndsWith(".docx", StringComparison.Ordinal) ? AttachmentKind.Document : AttachmentKind.Drawing2d, name, "application/octet-stream", size, 5000, Guid.CreateVersion7()).Value;

    [Fact]
    public void A_dwg_starts_pending_and_any_other_file_has_no_preview_V1()
    {
        Assert.Equal(PreviewStatus.Pending, Make("plan.dwg").PreviewStatus);
        Assert.Equal(PreviewStatus.None, Make("plan.pdf").PreviewStatus);
    }

    [Fact]
    public void Marking_the_preview_ready_keeps_its_object_key_V1()
    {
        var attachment = Make();

        attachment.MarkPreviewReady($"{attachment.StorageKey}.dxf");

        Assert.Equal(PreviewStatus.Ready, attachment.PreviewStatus);
        Assert.Equal($"{attachment.StorageKey}.dxf", attachment.PreviewKey);
    }

    [Fact]
    public void Marking_the_preview_failed_leaves_no_key_and_the_original_alone_V1()
    {
        var attachment = Make();

        attachment.MarkPreviewFailed();

        Assert.Equal(PreviewStatus.Failed, attachment.PreviewStatus);
        Assert.Null(attachment.PreviewKey);
        Assert.Equal("plan.dwg", attachment.FileName);
        Assert.Equal(1000, attachment.Size);
    }

    [Fact]
    public void Replacing_the_content_sets_the_size_and_touches_the_update_stamp_O2()
    {
        var attachment = Make("report.docx", 1000);
        var by = Guid.CreateVersion7();

        var replaced = attachment.ReplaceContent(2500, 5000, Now, by);

        Assert.True(replaced.IsSuccess);
        Assert.Equal(2500, attachment.Size);
        Assert.Equal(Now, attachment.UpdatedAt);
        Assert.Equal(by, attachment.UpdatedBy);
    }

    [Fact]
    public void Replacing_with_the_same_size_still_touches_the_update_stamp_O2()
    {
        var attachment = Make("report.docx", 1000);

        Assert.True(attachment.ReplaceContent(1000, 5000, Now, null).IsSuccess);

        Assert.Equal(Now, attachment.UpdatedAt);
    }

    [Fact]
    public void Replacing_keeps_the_name_kind_folder_and_storage_key_O3()
    {
        var folder = Guid.CreateVersion7();
        var attachment = Attachment.Create(AttachmentOwnerType.BomNode, Owner, null, AttachmentKind.Quality, "form.xlsx", "x", 100, 5000, null, folderId: folder).Value;
        var key = attachment.StorageKey;

        attachment.ReplaceContent(300, 5000, Now, null);

        Assert.Equal(("form.xlsx", AttachmentKind.Quality, folder, key), (attachment.FileName, attachment.Kind, attachment.FolderId, attachment.StorageKey));
    }

    [Theory]
    [InlineData(0, "File.Empty")]
    [InlineData(-1, "File.Empty")]
    [InlineData(5001, "File.TooLarge")]
    public void A_replacement_that_is_empty_or_over_the_limit_changes_nothing_O3(long size, string code)
    {
        var attachment = Make("report.docx", 1000);

        var replaced = attachment.ReplaceContent(size, 5000, Now, null);

        Assert.Equal(code, replaced.Error.Code);
        Assert.Equal(1000, attachment.Size);
        Assert.Null(attachment.UpdatedAt);
    }
}
