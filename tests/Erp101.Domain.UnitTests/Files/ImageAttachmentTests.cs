using Erp101.Domain.Files;

namespace Erp101.Domain.UnitTests.Files;

/// <summary>Spec 10 §4 (I1 to I3): the component picture is a normal attachment of kind image.</summary>
public sealed class ImageAttachmentTests
{
    private static readonly Guid Owner = Guid.CreateVersion7();
    private const long TwoMegabytes = 2L * 1024 * 1024;

    private static Domain.Common.Result<Attachment> Make(
        string name = "photo.png", string contentType = "image/png", long size = 1000, long max = AttachmentRules.DefaultMaxBytes, AttachmentOwnerType owner = AttachmentOwnerType.BomNode) =>
        Attachment.Create(owner, Owner, null, AttachmentKind.Image, name, contentType, size, max, Guid.CreateVersion7());

    [Theory]
    [InlineData("a.png", true)]
    [InlineData("a.JPG", true)]
    [InlineData("a.jpeg", true)]
    [InlineData("a.webp", true)]
    [InlineData("a.gif", false)]
    [InlineData("a.svg", false)]
    [InlineData("a.pdf", false)]
    [InlineData("noextension", false)]
    public void Only_png_jpg_jpeg_and_webp_are_pictures_I1(string name, bool allowed)
    {
        var made = Make(name);

        Assert.Equal(allowed, made.IsSuccess);
        if (!allowed)
        {
            Assert.Equal("File.ExtensionNotAllowed", made.Error.Code);
        }
    }

    [Fact]
    public void The_stored_content_type_is_the_canonical_one_never_the_clients_text()
    {
        Assert.Equal("image/webp", Make("a.webp", " IMAGE/WebP ").Value.ContentType);
    }

    [Theory]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0 }, "image/png")]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0 }, "image/jpeg")]
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4, 0x57, 0x45, 0x42, 0x50 }, "image/webp")]
    [InlineData(new byte[] { 0x3C, 0x73, 0x76, 0x67, 0x20, 0x78, 0x6D, 0x6C, 0x6E, 0x73, 0x3D, 0x22 }, null)]
    [InlineData(new byte[] { 0x89, 0x50 }, null)]
    public void The_picture_type_is_read_from_its_first_bytes(byte[] head, string? expected) =>
        Assert.Equal(expected, AttachmentRules.DetectImageType(head));

    [Theory]
    [InlineData("image/png;x=y", "image/png")]
    [InlineData("text/html", null)]
    public void An_old_stored_type_is_reduced_to_an_allowed_one_or_nothing(string stored, string? expected) =>
        Assert.Equal(expected, AttachmentRules.CanonicalImageType(stored));

    [Theory]
    [InlineData("a.pdf", "application/pdf")]
    [InlineData("a.PNG", "image/png")]
    [InlineData("a.html", "application/octet-stream")]
    [InlineData("a.svg", "application/octet-stream")]
    [InlineData("a.step", "application/octet-stream")]
    public void The_download_type_comes_from_the_extension(string name, string expected) =>
        Assert.Equal(expected, AttachmentRules.ContentTypeFor(name));

    [Theory]
    [InlineData("image/png", true)]
    [InlineData("image/jpeg", true)]
    [InlineData("IMAGE/WEBP", true)]
    [InlineData("image/png; charset=binary", false)]
    [InlineData("image/png;x=<script>alert(1)</script>", false)]
    [InlineData("image/png, text/html", false)]
    [InlineData("image/svg+xml", false)]
    [InlineData("image/gif", false)]
    [InlineData("text/html", false)]
    [InlineData("application/octet-stream", false)]
    [InlineData("", false)]
    public void The_content_type_must_be_a_picture_type_I1(string contentType, bool allowed)
    {
        var made = Make(contentType: contentType);

        Assert.Equal(allowed, made.IsSuccess);
        if (!allowed)
        {
            Assert.Equal("File.ContentTypeNotAllowed", made.Error.Code);
        }
    }

    [Fact]
    public void A_picture_is_at_most_two_megabytes_even_when_files_may_be_larger_I2()
    {
        Assert.True(Make(size: TwoMegabytes).IsSuccess);
        var tooLarge = Make(size: TwoMegabytes + 1);
        Assert.Equal("File.TooLarge", tooLarge.Error.Code);
        Assert.Contains("2", tooLarge.Error.Description);
        Assert.Equal("File.Empty", Make(size: 0).Error.Code);
    }

    [Fact]
    public void The_general_limit_still_applies_when_it_is_smaller_I2()
    {
        Assert.Equal("File.TooLarge", Make(size: 1500, max: 1000).Error.Code);
        Assert.Equal(1000, AttachmentRules.MaxBytesFor(AttachmentKind.Image, 1000));
        Assert.Equal(TwoMegabytes, AttachmentRules.MaxBytesFor(AttachmentKind.Image, AttachmentRules.DefaultMaxBytes));
        Assert.Equal(AttachmentRules.DefaultMaxBytes, AttachmentRules.MaxBytesFor(AttachmentKind.Document, AttachmentRules.DefaultMaxBytes));
    }

    [Theory]
    [InlineData(AttachmentOwnerType.Material)]
    [InlineData(AttachmentOwnerType.Task)]
    [InlineData(AttachmentOwnerType.StockMovement)]
    public void Pictures_exist_only_on_components_I3(AttachmentOwnerType owner)
    {
        Assert.Equal("File.KindNotAllowed", Make(owner: owner).Error.Code);
    }

    [Fact]
    public void A_picture_has_the_image_kind_and_a_storage_key_under_its_component()
    {
        var picture = Make("صورة القاعدة.png").Value;

        Assert.Equal(AttachmentKind.Image, picture.Kind);
        Assert.Equal($"bom-node/{Owner}/{picture.Id}", picture.StorageKey);
    }
}
