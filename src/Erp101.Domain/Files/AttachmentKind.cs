namespace Erp101.Domain.Files;

/// <summary>The kind of a file, which decides the extensions allowed (A1). Only components use the kinds other than <c>document</c>;
/// <c>image</c> is the component's picture (spec 10).</summary>
public enum AttachmentKind
{
    Drawing2d = 0,
    Model3d = 1,
    Quality = 2,
    Document = 3,
    Image = 4,
}
