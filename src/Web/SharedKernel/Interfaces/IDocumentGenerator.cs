

using FTI.SQMS.Web.SharedKernel.Models.Storages;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IDocumentGenerator<in TRequest>
{
    public Task<GeneratedDocumentResponse> GenerateAsync(
        TRequest request,
        CancellationToken cancellationToken);
}
