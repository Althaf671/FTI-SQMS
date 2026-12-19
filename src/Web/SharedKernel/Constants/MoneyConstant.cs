

namespace FTI.SQMS.Web.SharedKernel.Constants;

internal static class MoneyConstant
{
    /// <summary>
    /// Minimum amount adalah IDR 100 (seratus)
    /// Maximum amoutn adalah IDR 1.000.000.000.000 (satu triliun)
    /// </summary>
    internal const decimal MinAmount = 100m;
    internal const decimal MaxAmount = 1_000_000_000_000m;
}