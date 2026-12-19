using FTI.SQMS.Web.Modules.Queues.Interfaces;
using FTI.SQMS.Web.Modules.Queues.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FTI.SQMS.Web.Pages.Display;

[AllowAnonymous]
public sealed class IndexModel : PageModel
{
    private readonly IQueueService _queueService;

    public IndexModel(IQueueService queueService)
    {
        _queueService = queueService;
    }

    public DisplayBoardResponse Board { get; private set; } = new();

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await _queueService.GetDisplayBoardAsync(cancellationToken);
        if (result.IsSuccess && result.Value is not null)
            Board = result.Value;
    }
}
