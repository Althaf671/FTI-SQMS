using System.Net;
using AspNetCoreHero.ToastNotification;
using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.Infrastructures.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;

namespace FTI.SQMS.Web.Extensions;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddWebServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        // Razor Pages
        services.AddRazorPages(options =>
        {
            options.Conventions.AuthorizeFolder("/Dashboard", AppPermissions.Dashboard.Read);
            options.Conventions.AuthorizeFolder("/Dashboard/Admin", AppPermissions.Queues.Read);
            options.Conventions.AuthorizeFolder("/VendorConsole", AppPolicies.VendorOnly);
        });

        // Antiforgery
        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.Name = environment.IsDevelopment()
                ? "DevAntiForgery"
                : "__AntiForgery";
            options.Cookie.SecurePolicy = environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;
        });

        // Localization

        // CORS

        // Rate Limiting
        services.AddRateLimiting(configuration);

        // Reverse proxy (Cloudflare Tunnel -> Nginx Docker bridge -> App)
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 2;

            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        // Notification
        services.AddNotyf(config =>
        {
            config.DurationInSeconds = 5;
            config.IsDismissable = true;
            config.Position = NotyfPosition.TopRight;
        });

        // Temp data cookie
        services.Configure<CookieTempDataProviderOptions>(options =>
        {
            options.Cookie.Name = environment.IsDevelopment()
                ? "DEV-TEMPDATA"
                : "TEMPDATA";
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
        });

        // Health check
        services.AddHealthChecks();

        return services;
    }
}