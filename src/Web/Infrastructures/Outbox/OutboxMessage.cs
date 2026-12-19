

using System.Text.Json;
using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.Infrastructures.Outbox;

/// <summary>
/// <para>Merepresentasikan pesan domain event yang disimpan secara transaksional di tabel outbox.</para>
///
/// Menjamin pengiriman domain event bersifat <em>at-least-once</em> melalui
/// <see cref="OutboxProcessorWorker"/> dan dibersihkan berkala oleh <see cref="OutboxRetentionWorker"/>.
/// </summary>
internal sealed class OutboxMessage
{
    /// <summary>Id unik pesan outbox (diambil dari Id domain event).</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>Nama tipe CLR domain event untuk proses deserialisasi.</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>Payload JSON hasil serialisasi domain event.</summary>
    public string Payload { get; init; } = string.Empty;

    /// <summary>Waktu domain event terjadi (UTC).</summary>
    public DateTimeOffset OccurredOn { get; init; }

    /// <summary>Waktu pesan berhasil diproses oleh worker (UTC), kosong jika belum diproses.</summary>
    public DateTimeOffset? ProcessedAt { get; set; }

    /// <summary>Jumlah percobaan ulang pengiriman yang gagal.</summary>
    public int Attempts { get; set; }

    /// <summary>Pesan error terakhir jika pengiriman gagal, kosong jika berhasil.</summary>
    public string? Error { get; set; }

    public static OutboxMessage From(IDomainEvent domainEvent) => new()
    {
        Id = domainEvent.Id,
        Type = domainEvent.GetType().AssemblyQualifiedName ?? domainEvent.GetType().FullName ?? "Unknown Outbox Message",
        Payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType()),
        OccurredOn = domainEvent.OccuredAt.ToUniversalTime()
    };
}
