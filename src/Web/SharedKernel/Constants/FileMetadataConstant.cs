

namespace FTI.SQMS.Web.SharedKernel.Constants;

internal static class FileMetadataConstant
{
    public const int MinPublicIdLength = 3;
    public const int MaxPublicIdLength = 255;

    public static readonly string[] AllowedDomains =
    [
        "res.cloudinary.com"
    ];
}
