using System.Diagnostics;
using System.Net.Sockets;
using System.Security.Claims;
using FTI.SQMS.Web.Infrastructures.Identity;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FTI.SQMS.Web.Pages;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    private readonly IWebHostEnvironment _env;

    public ErrorModel(IWebHostEnvironment env)
    {
        _env = env;
    }

    public new int StatusCode { get; private set; } = 500;
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public string Icon { get; private set; } = "ph-warning-octagon";
    public string RequestId { get; private set; } = string.Empty;
    public bool ShowDetails { get; private set; }
    public string? RequestPath { get; private set; }
    public string? CurrentUser { get; private set; }
    public string? CurrentRoles { get; private set; }
    public string? ExceptionType { get; private set; }
    public string? ExceptionMessage { get; private set; }
    public string? StackTrace { get; private set; }

    public void OnPost(int? statusCode, string? returnUrl = null) => OnGet(statusCode, returnUrl);

    public void OnGet(int? statusCode, string? returnUrl = null)
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

        var exFeature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        var statusFeature = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
        var ex = exFeature?.Error;

        StatusCode = statusCode ?? 500;
        Response.StatusCode = StatusCode;

        RequestPath = !string.IsNullOrWhiteSpace(returnUrl)
            ? returnUrl
            : exFeature?.Path ?? statusFeature?.OriginalPath ?? HttpContext.Request.Path.Value;

        (Title, Message, Icon) = ex?.GetBaseException() switch
        {
            SocketException => (
                "Database tidak dapat dihubungi",
                "Server tidak bisa terhubung ke database. Coba lagi beberapa saat.",
                "ph-database"),
            _ => StatusCode switch
            {
                400 => ("Permintaan tidak valid", "Sesi formulir kedaluwarsa atau cookie telah dihapus. Muat ulang halaman lalu coba lagi.", "ph-warning-circle"),
                404 => ("Halaman tidak ditemukan", "Halaman yang Anda cari tidak tersedia atau sudah dipindahkan.", "ph-compass"),
                403 => ("Akses ditolak", "Akun Anda tidak memiliki izin untuk membuka halaman ini.", "ph-shield-slash"),
                401 => ("Perlu masuk terlebih dahulu", "Silakan masuk menggunakan akun yang sesuai untuk melanjutkan.", "ph-lock-key"),
                429 => ("Terlalu banyak permintaan", "Mohon tunggu beberapa saat sebelum mencoba kembali.", "ph-hourglass"),
                _ => ("Internal Server Error", "Maaf, terjadi kendala pada server. Silakan coba lagi beberapa saat.", "ph-warning-octagon")
            }
        };

        var isPrivileged = _env.IsDevelopment()
            || User.IsInRole(AppRoles.SuperAdmin)
            || User.IsInRole(AppRoles.Vendor);

        ShowDetails = isPrivileged;
        if (ShowDetails)
        {
            CurrentUser = User.Identity?.IsAuthenticated == true
                ? $"{User.Identity.Name} ({User.FindFirstValue(ClaimTypes.Email)})"
                : "Anonymous";
            var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray();
            CurrentRoles = roles.Length > 0 ? string.Join(", ", roles) : "-";

            if (ex is not null)
            {
                ExceptionType = ex.GetType().FullName;
                ExceptionMessage = ex.Message;
                StackTrace = ex.ToString();
            }
        }
    }
}
