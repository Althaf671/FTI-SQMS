

namespace FTI.SQMS.Web.SharedKernel.Helpers;

public static class TimeHelper
{
    private static readonly TimeZoneInfo Wib =
        TimeZoneInfo.FindSystemTimeZoneById("Asia/Jakarta");

    /// <summary>
    /// Rentang waktu [Start, End) dalam UTC (offset 0), 
    /// siap dipakai di query Npgsql.
    /// </summary>
    public readonly record struct Period(DateTimeOffset Start, DateTimeOffset End);

    public static DateTimeOffset NowWib(DateTimeOffset? utcNow = null) =>
        TimeZoneInfo.ConvertTime(utcNow ?? DateTimeOffset.UtcNow, Wib);

    /// <summary>
    /// Konversi DateTimeOffset apa pun ke WIB, untuk ditampilkan ke pengguna.
    /// </summary>
    public static DateTimeOffset ToWib(DateTimeOffset value) =>
        TimeZoneInfo.ConvertTime(value, Wib);

    /// <summary>
    /// Jam dinding WIB (tanpa offset) menjadi DateTimeOffset UTC.
    /// </summary>
    public static DateTimeOffset WibToUtc(DateTime wibLocal)
    {
        var unspecified = DateTime.SpecifyKind(wibLocal, DateTimeKind.Unspecified);
        return new DateTimeOffset(unspecified, Wib.GetUtcOffset(unspecified)).ToUniversalTime();
    }

    /// <summary>
    /// Hari kalender WIB (00:00 s.d. 24:00). 
    /// offsetDays: 0 = hari ini, -1 = kemarin
    /// .</summary>
    public static Period Day(int offsetDays = 0, DateTimeOffset? utcNow = null)
    {
        var start = NowWib(utcNow).Date.AddDays(offsetDays);
        return new Period(WibToUtc(start), WibToUtc(start.AddDays(1)));
    }

    /// <summary>
    /// Bulan kalender WIB (tanggal 1 s.d. tanggal 1 bulan berikutnya). 
    /// offsetMonths: 0 = bulan ini, -1 = bulan lalu.
    /// </summary>
    public static Period Month(int offsetMonths = 0, DateTimeOffset? utcNow = null)
    {
        var now = NowWib(utcNow);
        var start = new DateTime(now.Year, now.Month, 1).AddMonths(offsetMonths);
        return new Period(WibToUtc(start), WibToUtc(start.AddMonths(1)));
    }

    public readonly record struct Comparison(Period Current, Period Previous);

    /// <summary>
    /// Hari ini (00:00 WIB s.d. sekarang) vs kemarin (00:00 s.d. jam yang sama).
    /// </summary>
    public static Comparison DaySoFar(DateTimeOffset? utcNow = null)
    {
        var now = utcNow ?? DateTimeOffset.UtcNow;
        var nowWib = NowWib(now);

        var todayStart = nowWib.Date;
        var elapsed = nowWib.DateTime - todayStart;

        var curStart = WibToUtc(todayStart);
        var prevStart = WibToUtc(todayStart.AddDays(-1));

        return new Comparison(
            new Period(curStart, now.ToUniversalTime()),
            new Period(prevStart, prevStart + elapsed));
    }

    /// <summary>
    /// Bulan ini (tgl 1 s.d. sekarang) vs bulan lalu (tgl 1 s.d. titik yang sama).
    /// </summary>
    public static Comparison MonthSoFar(DateTimeOffset? utcNow = null)
    {
        var now = utcNow ?? DateTimeOffset.UtcNow;
        var nowWib = NowWib(now);

        var monthStartLocal = new DateTime(nowWib.Year, nowWib.Month, 1);
        var elapsed = nowWib.DateTime - monthStartLocal;

        var curStart = WibToUtc(monthStartLocal);
        var prevStart = WibToUtc(monthStartLocal.AddMonths(-1));

        var prevEnd = prevStart + elapsed;
        if (prevEnd > curStart) prevEnd = curStart;

        return new Comparison(
            new Period(curStart, now.ToUniversalTime()),
            new Period(prevStart, prevEnd));
    }
}