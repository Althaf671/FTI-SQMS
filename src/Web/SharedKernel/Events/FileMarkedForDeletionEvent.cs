

using FTI.SQMS.Web.SharedKernel.Abstractions;

namespace FTI.SQMS.Web.SharedKernel.Events;

internal sealed record FileMarkedForDeletionEvent(string PublicId) : DomainEvent;