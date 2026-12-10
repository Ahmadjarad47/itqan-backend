using Erp101.Domain.Files;

namespace Erp101.Domain.UnitTests.Files;

/// <summary>Spec 18: D1 (names, depth), D3 (cycle), D5 (kind inference), V1 (DWG pending).</summary>
public sealed class FolderTests
{
    private static readonly Guid Owner = Guid.CreateVersion7();

    [Theory]
    [InlineData("  رسومات  ", "رسومات")]
    [InlineData("A", "A")]
    [InlineData("v1.2 (final)", "v1.2 (final)")]
    public void A_name_is_trimmed_D1(string input, string expected) => Assert.Equal(expected, FolderRules.CleanName(input).Value);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("a:b")]
    [InlineData("a*b")]
    [InlineData("a?b")]
    [InlineData("a\"b")]
    [InlineData("a<b")]
    [InlineData("a>b")]
    [InlineData("a|b")]
    [InlineData("a\tb")]
    public void A_bad_name_is_refused_D1(string input) => Assert.Equal("Folder.InvalidName", FolderRules.CleanName(input).Error.Code);

    [Fact]
    public void A_name_is_at_most_120_characters_D1()
    {
        Assert.True(FolderRules.CleanName(new string('a', 120)).IsSuccess);
        Assert.Equal("Folder.InvalidName", FolderRules.CleanName(new string('a', 121)).Error.Code);
        Assert.Equal("Folder.InvalidName", FolderRules.CleanName(null).Error.Code);
    }

    [Fact]
    public void Names_are_compared_ignoring_case_D1() => Assert.True(FolderRules.SameName("Drawings", "dRAWINGS"));

    [Fact]
    public void Folders_are_for_components_only()
    {
        Assert.Equal("Folder.OwnerNotSupported", Folder.Create(AttachmentOwnerType.Material, Owner, null, "x").Error.Code);
        var folder = Folder.Create(AttachmentOwnerType.BomNode, Owner, null, " x ").Value;
        Assert.Equal("x", folder.Name);
        Assert.Equal("Folder.InvalidName", folder.Rename("a/b").Error.Code);
        Assert.Equal("x", folder.Name);
        Assert.True(folder.Rename("y").IsSuccess);
        Assert.Equal("y", folder.Name);
    }

    private static (Dictionary<Guid, Guid?> Parents, Guid[] Ids) Chain(int length)
    {
        var ids = Enumerable.Range(0, length).Select(_ => Guid.CreateVersion7()).ToArray();
        var parents = new Dictionary<Guid, Guid?>();
        for (var i = 0; i < length; i++)
        {
            parents[ids[i]] = i == 0 ? null : ids[i - 1];
        }

        return (parents, ids);
    }

    [Fact]
    public void Depth_counts_from_the_top_level_D1()
    {
        var (parents, ids) = Chain(3);

        Assert.Equal(0, FolderRules.DepthOf(null, parents));
        Assert.Equal(1, FolderRules.DepthOf(ids[0], parents));
        Assert.Equal(3, FolderRules.DepthOf(ids[2], parents));
        Assert.Equal(3, FolderRules.HeightOf(ids[0], parents));
        Assert.Equal(1, FolderRules.HeightOf(ids[2], parents));
    }

    [Fact]
    public void A_move_must_keep_the_tree_within_ten_levels_D1()
    {
        var (parents, ids) = Chain(8);
        var lone = Guid.CreateVersion7();
        var branch = Guid.CreateVersion7();
        parents[lone] = null;
        parents[branch] = lone; // a two-level tree

        Assert.True(FolderRules.FitsDepth(branch, ids[7], parents)); // 8 + 1 = 9
        Assert.True(FolderRules.FitsDepth(lone, ids[7], parents)); // 8 + 2 = 10
        parents[Guid.CreateVersion7()] = branch; // now three levels
        Assert.False(FolderRules.FitsDepth(lone, ids[7], parents)); // 8 + 3 = 11
    }

    [Fact]
    public void A_folder_never_moves_into_itself_or_a_sub_folder_D3()
    {
        var (parents, ids) = Chain(3);

        Assert.True(FolderRules.WouldCycle(ids[0], ids[0], parents));
        Assert.True(FolderRules.WouldCycle(ids[0], ids[2], parents));
        Assert.False(FolderRules.WouldCycle(ids[2], ids[0], parents));
        Assert.False(FolderRules.WouldCycle(ids[1], null, parents));
        Assert.Equal(ids, FolderRules.SubtreeOf(ids[0], parents));
    }

    [Theory]
    [InlineData("a.pdf", AttachmentKind.Drawing2d)]
    [InlineData("A.DWG", AttachmentKind.Drawing2d)]
    [InlineData("a.step", AttachmentKind.Model3d)]
    [InlineData("a.docx", AttachmentKind.Quality)]
    [InlineData("a.png", AttachmentKind.Document)]
    [InlineData("a.zip", AttachmentKind.Document)]
    public void The_kind_is_the_first_whose_built_in_list_holds_the_extension_D5(string name, AttachmentKind expected) =>
        Assert.Equal(expected, AttachmentRules.InferKind(name, null));

    [Fact]
    public void An_extension_in_no_list_has_no_kind_D5()
    {
        Assert.Null(AttachmentRules.InferKind("run.exe", null));
        Assert.Null(AttachmentRules.InferKind("noextension", null));
        Assert.Contains("dwg", AttachmentRules.AllowedForInference(null));
    }

    [Fact]
    public void The_stored_lists_replace_the_built_in_ones_per_kind_D5()
    {
        var stored = new Dictionary<AttachmentKind, IReadOnlyCollection<string>>
        {
            [AttachmentKind.Drawing2d] = ["dxf"], // pdf left this list
            [AttachmentKind.Quality] = ["pdf", "txt"],
        };

        Assert.Equal(AttachmentKind.Quality, AttachmentRules.InferKind("a.pdf", stored));
        Assert.Equal(AttachmentKind.Quality, AttachmentRules.InferKind("a.txt", stored));
        Assert.Equal(AttachmentKind.Drawing2d, AttachmentRules.InferKind("a.dxf", stored));
        Assert.Null(AttachmentRules.InferKind("a.dwg", stored));
        Assert.Equal(AttachmentKind.Model3d, AttachmentRules.InferKind("a.step", stored)); // no stored row: the built-in list
    }

    [Fact]
    public void Only_component_files_have_a_folder_D2()
    {
        var folder = Guid.CreateVersion7();
        var onNode = Attachment.Create(AttachmentOwnerType.BomNode, Owner, null, AttachmentKind.Document, "a.pdf", "application/pdf", 10, 100, null, folderId: folder);
        var onCard = Attachment.Create(AttachmentOwnerType.Material, Owner, null, AttachmentKind.Document, "a.pdf", "application/pdf", 10, 100, null, folderId: folder);

        Assert.Equal(folder, onNode.Value.FolderId);
        Assert.Equal("Folder.OwnerNotSupported", onCard.Error.Code);
        Assert.Equal("Folder.OwnerNotSupported", Attachment.Create(AttachmentOwnerType.Material, Owner, null, AttachmentKind.Document, "a.pdf", "application/pdf", 10, 100, null).Value.MoveTo(folder).Error.Code);

        var moved = onNode.Value;
        Assert.True(moved.MoveTo(null).IsSuccess);
        Assert.Null(moved.FolderId);
    }

    [Theory]
    [InlineData("plan.dwg", PreviewStatus.Pending)]
    [InlineData("PLAN.DWG", PreviewStatus.Pending)]
    [InlineData("plan.dxf", PreviewStatus.None)]
    [InlineData("plan.pdf", PreviewStatus.None)]
    public void A_dwg_starts_pending_V1(string name, PreviewStatus expected)
    {
        var created = Attachment.Create(AttachmentOwnerType.BomNode, Owner, null, AttachmentKind.Drawing2d, name, "application/octet-stream", 10, 100, null);

        Assert.Equal(expected, created.Value.PreviewStatus);
    }
}
