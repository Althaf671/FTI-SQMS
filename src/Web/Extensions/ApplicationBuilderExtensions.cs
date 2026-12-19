using FTI.SQMS.Web.Middlewares;

namespace FTI.SQMS.Web.Extensions;

internal static class ApplicationBuilderExtensions
{
    public static WebApplication UseWebApplication(
        this WebApplication app)
    {
        // Reverse proxy
        app.UseForwardedHeaders();

        // Exception handling & HSTS
        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseExceptionHandler("/Error");
            app.UseHsts();
        }

        // Request logging, traffic & exception tracking
        app.UseMiddleware<RequestLoggingMiddleware>();

        app.UseWhen(
            ctx => !ctx.Request.Path.StartsWithSegments("/api"),
            branch => branch.UseStatusCodePagesWithReExecute("/Error/{0}"));

        // HTTPS redirection
        app.UseHttpsRedirection();

        // Static map
        app.UseStaticFiles();

        // Routing
        app.UseRouting();

        // Notifications
        app.UseNotyf();

        // Rate limiting
        app.UseRateLimiter();

        // Authentication
        app.UseAuthentication();

        // Authorization
        app.UseAuthorization();

        // Feature flags gate
        app.UseMiddleware<FeatureGateMiddleware>();

        // Health check
        app.MapHealthChecks("/health");

        return app;
    }

    public static WebApplication MapWebEndpoints(
        this WebApplication app)
    {
        // Static assets
        app.MapStaticAssets();

        // Razor Pages
        app.MapRazorPages()
           .WithStaticAssets();

        return app;
    }
}