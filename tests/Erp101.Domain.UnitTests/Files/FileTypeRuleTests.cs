using Erp101.Domain.Files;

namespace Erp101.Domain.UnitTests.Files;

public sealed class FileTypeRuleTests
{
    [Fact]
    public void Extensions_are_trimmed_lower_cased_and_lose_a_leading_dot_F1()
    {
        var rule = FileTypeRule.Create(AttachmentKind.Model3d, [" .STEP ", "SldAsm", "x3d"]).Value;

        Assert.Equal(["step", "sldasm", "x3d"], rule.Extensions);
        Assert.Equal(AttachmentKind.Model3d, rule.Kind);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(".")]
    [InlineData("a.b")]
    [InlineData("a b")]
    [InlineData("ملف")]
    [InlineData("a-b")]
    [InlineData("1234567890123456")]
    public void An_extension_must_be_one_to_fifteen_letters_or_digits_F1(string value)
    {
        var made = FileTypeRule.Create(AttachmentKind.Document, ["pdf", value]);

        Assert.True(made.IsFailure);
        Assert.Equal("FileType.InvalidExtension", made.Error.Code);
        Assert.Contains(value, made.Error.Description);
    }

    [Fact]
    public void Fifteen_characters_is_allowed_F1()
    {
        Assert.True(FileTypeRule.Create(AttachmentKind.Document, ["abcdefghijklmno"]).IsSuccess);
    }

    [Fact]
    public void Duplicates_are_dropped_keeping_the_first_and_the_order_F2()
    {
        var rule = FileTypeRule.Create(AttachmentKind.Quality, ["pdf", "DOCX", ".pdf", "xlsx", "docx"]).Value;

        Assert.Equal(["pdf", "docx", "xlsx"], rule.Extensions);
    }

    [Fact]
    public void A_list_needs_at_least_one_extension_F2()
    {
        var made = FileTypeRule.Create(AttachmentKind.Document, []);

        Assert.Equal("FileType.Empty", made.Error.Code);
    }

    [Fact]
    public void A_list_has_at_most_fifty_extensions_after_dropping_duplicates_F2()
    {
        var fifty = Enumerable.Range(0, 50).Select(i => $"e{i}").ToList();

        Assert.True(FileTypeRule.Create(AttachmentKind.Document, fifty).IsSuccess);
        Assert.True(FileTypeRule.Create(AttachmentKind.Document, [.. fifty, "E0", "e1"]).IsSuccess);
        Assert.Equal("FileType.TooMany", FileTypeRule.Create(AttachmentKind.Document, [.. fifty, "e50"]).Error.Code);
    }

    [Fact]
    public void The_picture_has_no_editable_list()
    {
        Assert.Equal("FileType.NotFound", FileTypeRule.Create(AttachmentKind.Image, ["png"]).Error.Code);
    }

    [Fact]
    public void Update_replaces_the_list_and_a_failure_keeps_the_old_one()
    {
        var rule = FileTypeRule.Create(AttachmentKind.Model3d, ["step"]).Value;

        Assert.True(rule.Update([".SLDASM", "step"]).IsSuccess);
        Assert.Equal(["sldasm", "step"], rule.Extensions);

        Assert.Equal("FileType.InvalidExtension", rule.Update(["ok", "no way"]).Error.Code);
        Assert.Equal("FileType.Empty", rule.Update([]).Error.Code);
        Assert.Equal(["sldasm", "step"], rule.Extensions);
    }

    [Theory]
    [InlineData("a.sldasm", true)]
    [InlineData("a.SLDASM", true)]
    [InlineData("a.step", false)]
    public void An_upload_follows_the_given_list_F3(string name, bool allowed)
    {
        var made = Attachment.Create(
            AttachmentOwnerType.BomNode, Guid.CreateVersion7(), null, AttachmentKind.Model3d, name, "application/octet-stream", 100, 5000, Guid.CreateVersion7(),
            allowedExtensions: ["sldasm"]);

        Assert.Equal(allowed, made.IsSuccess);
        if (!allowed)
        {
            Assert.Equal("File.ExtensionNotAllowed", made.Error.Code);
            Assert.Contains("sldasm", made.Error.Description);
        }
    }

    [Fact]
    public void The_picture_ignores_a_given_list_and_the_defaults_are_kept()
    {
        var made = Attachment.Create(
            AttachmentOwnerType.BomNode, Guid.CreateVersion7(), null, AttachmentKind.Image, "a.sldasm", "image/png", 100, 5000, null, allowedExtensions: ["sldasm"]);

        Assert.Equal("File.ExtensionNotAllowed", made.Error.Code);
        Assert.Equal(["pdf", "dxf", "dwg"], AttachmentRules.DefaultExtensions(AttachmentKind.Drawing2d));
    }
}
