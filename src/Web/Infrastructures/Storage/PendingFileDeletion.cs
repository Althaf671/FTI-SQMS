namespace FTI.SQMS.Web.Infrastructures.Storage;

/// <summary>
/// <para>Merepresentasikan antrean file di object storage yang ditandai untuk dihapus oleh FileRetentionWorker.</para>
///
/// Baris dibuat ketika domain memicu <c>FileMarkedForDeletionEvent</c> dan akan dihapus
/// secara fisik dari Cloudinary setelah melewati <c>ScheduledDeleteAt</c>.
/// </summary>
internal sealed class PendingFileDeletion
{
    /// <summary>Id unik antrean penghapusan file.</summary>
    public string Id { get; private set; } = null!;

    /// <summary>Public ID asli file di storage provider yang akan dihapus.</summary>
    public string PublicId { get; private set; } = null!;

    /// <summary>Waktu file ditandai untuk dihapus (UTC).</summary>
    public DateTimeOffset MarkedAt { get; private set; }

    /// <summary>Waktu jadwal penghapusan fisik oleh retention worker (UTC).</summary>
    public DateTimeOffset ScheduledDeleteAt { get; private set; }

    /// <summary>Jumlah percobaan ulang penghapusan yang gagal.</summary>
    public int RetryCount { get; private set; }

    /// <summary>Pesan error terakhir jika penghapusan gagal, kosong jika belum pernah gagal.</summary>
    public string? LastError { get; private set; }

    private PendingFileDeletion() { }

    private PendingFileDeletion(
        string id,
        string publicId,
        DateTimeOffset markedAt,
        DateTimeOffset scheduledDeleteAt)
    {
        Id = id;
        PublicId = publicId;
        MarkedAt = markedAt;
        ScheduledDeleteAt = scheduledDeleteAt;
        RetryCount = 0;
        LastError = null;
    }

    public static PendingFileDeletion Create(
        string publicId,
        DateTimeOffset now,
        TimeSpan retentionPeriod)
    {
        var utcNow = now.ToUniversalTime();

        return new PendingFileDeletion(
            id: Ulid.NewUlid().ToString(),
            publicId: publicId.Trim(),
            markedAt: utcNow,
            scheduledDeleteAt: utcNow.Add(retentionPeriod));
    }

    public void RecordFailure(string error)
    {
        RetryCount += 1;
        LastError = error.Length > 500 ? error[..500] : error;
    }
}
