

using System.Globalization;
using FTI.SQMS.Web.SharedKernel.Enums;
using FTI.SQMS.Web.SharedKernel.Helpers;
using FTI.SQMS.Web.SharedKernel.Models.Views;

namespace FTI.SQMS.Web.SharedKernel.Extensions;

public static class MetricExtension
{
    private static readonly CultureInfo Idn = CultureInfo.GetCultureInfo("id-ID");

    public static MetricTrend ToTrend(this MetricResponse metric) =>
        metric.TrendValue > 0 ? MetricTrend.Positive : MetricTrend.Nutral;

    public static string ToTrendText(this MetricResponse metric) =>
        metric.TrendValue.ToString("N0", Idn);

    public static string ToTrendRupiahText(this MetricResponse metric) =>
        NumberFormatter.RupiahCompact(metric.TrendValue);
}