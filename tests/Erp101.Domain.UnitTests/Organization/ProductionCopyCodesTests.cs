using Erp101.Domain.Organization;

namespace Erp101.Domain.UnitTests.Organization;

/// <summary>Spec 19, T3: how component codes follow the new project code.</summary>
public sealed class ProductionCopyCodesTests
{
    [Theory]
    [InlineData("RADP-A102", "RADP")]
    [InlineData("RADP", "RADP")]
    [InlineData(" PRD1-4.3.4 ", "PRD1")]
    public void The_prefix_is_the_part_before_the_first_dash(string code, string expected) =>
        Assert.Equal(expected, ProductionCopyCodes.PrefixOf(code));

    [Theory]
    [InlineData("RADP-4.3.4", "PRD1-4.3.4")]
    [InlineData("RADP-1", "PRD1-1")]
    [InlineData("RADP-A-2", "PRD1-A-2")]
    public void A_code_with_the_old_prefix_takes_the_new_one(string code, string expected) =>
        Assert.Equal(expected, ProductionCopyCodes.Remap(code, "RADP", "PRD1"));

    [Theory]
    [InlineData("XYZ-3", "PRD1-XYZ-3")]
    [InlineData("RADPX-3", "PRD1-RADPX-3")]
    [InlineData("7", "PRD1-7")]
    public void A_code_without_the_old_prefix_gets_the_new_prefix_in_front(string code, string expected) =>
        Assert.Equal(expected, ProductionCopyCodes.Remap(code, "RADP", "PRD1"));

    [Fact]
    public void The_new_prefix_must_differ_from_the_templates()
    {
        Assert.True(ProductionCopyCodes.CheckPrefixes("RADP-A102", "RADP-A103").IsFailure);
        Assert.True(ProductionCopyCodes.CheckPrefixes("RADP-A102", "radp-X").IsFailure);
        Assert.True(ProductionCopyCodes.CheckPrefixes("RADP-A102", "PRD1-A102").IsSuccess);
        Assert.Equal("Project.InvalidCode", ProductionCopyCodes.CheckPrefixes("RADP-1", "RADP-2").Error.Code);
    }

    [Fact]
    public void Remapping_keeps_the_codes_unique_when_the_old_ones_were()
    {
        string[] codes = ["RADP-1", "RADP-1.1", "RADP-2", "OTHER-1"];
        var mapped = codes.Select(c => ProductionCopyCodes.Remap(c, "RADP", "PRD1")).ToList();
        Assert.Equal(mapped.Count, mapped.Distinct().Count());
    }
}
