namespace Erp101.Domain.Bom;

/// <summary>Level names shown to users. The level is the node's depth, so there is no limit on levels.</summary>
public static class BomLevels
{
    private static readonly string[] Titles = ["المنتج النهائي", "المكونات الرئيسية", "المكونات الفرعية"];

    public static string Title(int level) =>
        level >= 0 && level < Titles.Length ? Titles[level] : "مكونات فرعية / أجزاء تفصيلية";
}
