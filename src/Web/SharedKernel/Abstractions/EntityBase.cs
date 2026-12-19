

using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.SharedKernel.Abstractions;

internal abstract class EntityBase : IEntity
{
    public string Id { get; private set; } = string.Empty;
    public DateTimeOffset? UpdatedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public uint RowVersion { get; private set; }

    private readonly List<IDomainEvent> _domainEvents = new();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected EntityBase() { }

    protected EntityBase(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("ID tidak boleh kosong.", nameof(id));

        Id = id;
        IsDeleted = false;
        DeletedAt = null;
        UpdatedAt = null;
        CreatedAt = DateTimeOffset.UtcNow.ToUniversalTime();
    }

    protected void MarkAsUpdated()
    {
        UpdatedAt = DateTimeOffset.UtcNow.ToUniversalTime();
    }

    protected void MarkAsDeleted()
    {
        IsDeleted = true;
        DeletedAt = DateTimeOffset.UtcNow.ToUniversalTime();
    }

    protected void RaiseEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}