using System.Security.Claims;
using FTI.SQMS.Web.Infrastructures.Identity.Options;
using FTI.SQMS.Web.Infrastructures.Persistance;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace FTI.SQMS.Web.Infrastructures.Identity;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddIdentityInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        // Options binding and validation
        services.AddOptions<AdminCredentialsOptions>()
            .Bind(configuration.GetSection(AdminCredentialsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<VendorCredentialsOptions>()
            .Bind(configuration.GetSection(VendorCredentialsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<AuthenticationCookieOptions>()
            .Bind(configuration.GetSection(AuthenticationCookieOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<IdentitySettingsOptions>()
            .Bind(configuration.GetSection(IdentitySettingsOptions.SectionName));

        // Options unwrapping
        services.AddSingleton(serviceProvider =>
            serviceProvider.GetRequiredService<IOptions<AdminCredentialsOptions>>().Value);

        services.AddSingleton(serviceProvider =>
            serviceProvider.GetRequiredService<IOptions<VendorCredentialsOptions>>().Value);

        // Options mapping
        services.AddIdentity<ApplicationUser, IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.AddOptions<IdentityOptions>()
            .Configure<IOptions<IdentitySettingsOptions>>((options, settings) =>
            {
                IdentitySettingsOptions identity = settings.Value;

                options.Lockout.MaxFailedAccessAttempts = identity.Lockout.MaxFailedAccessAttempts;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(identity.Lockout.DefaultLockoutTimeSpanInMinutes);
                options.Lockout.AllowedForNewUsers = identity.Lockout.AllowedForNewUsers;

                options.Password.RequiredLength = identity.Password.RequiredLength;
                options.Password.RequiredUniqueChars = identity.Password.RequiredUniqueChars;
                options.Password.RequireUppercase = identity.Password.RequireUppercase;
                options.Password.RequireLowercase = identity.Password.RequireLowercase;
                options.Password.RequireNonAlphanumeric = identity.Password.RequireNonAlphanumeric;
                options.Password.RequireDigit = identity.Password.RequireDigit;

                options.User.RequireUniqueEmail = identity.User.RequireUniqueEmail;

                options.SignIn.RequireConfirmedEmail = identity.SignIn.RequireConfirmedEmail;
                options.SignIn.RequireConfirmedPhoneNumber = identity.SignIn.RequireConfirmedPhoneNumber;
            });

        services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
            .Configure<IOptions<AuthenticationCookieOptions>>((cookie, settings) =>
            {
                AuthenticationCookieOptions auth = settings.Value;

                cookie.Cookie.Name = auth.Name;
                cookie.Cookie.HttpOnly = true;
                cookie.Cookie.SecurePolicy = environment.IsDevelopment()
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always;

                cookie.LoginPath = auth.LoginPath;
                cookie.LogoutPath = auth.LogoutPath;
                cookie.AccessDeniedPath = auth.AccessDeniedPath;
                cookie.ExpireTimeSpan = TimeSpan.FromHours(auth.ExpireTimeSpanInHours);
                cookie.SlidingExpiration = auth.SlidingExpiration;

                cookie.Events = new CookieAuthenticationEvents
                {
                    OnRedirectToLogin = context =>
                    {
                        if (context.Request.Headers.ContainsKey("HX-Request"))
                        {
                            context.Response.Headers["HX-Redirect"] = context.RedirectUri;
                            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            return Task.CompletedTask;
                        }

                        context.Response.Redirect(context.RedirectUri);
                        return Task.CompletedTask;
                    },
                    OnRedirectToAccessDenied = context =>
                    {
                        if (context.Request.Headers.ContainsKey("HX-Request"))
                        {
                            context.Response.Headers["HX-Redirect"] = context.RedirectUri;
                            context.Response.StatusCode = StatusCodes.Status403Forbidden;
                            return Task.CompletedTask;
                        }

                        context.Response.Redirect(context.RedirectUri);
                        return Task.CompletedTask;
                    },
                    OnValidatePrincipal = async context =>
                    {
                        var path = context.HttpContext.Request.Path.Value ?? string.Empty;
                        if (path.StartsWith("/lib/", StringComparison.OrdinalIgnoreCase)
                            || path.StartsWith("/css/", StringComparison.OrdinalIgnoreCase)
                            || path.StartsWith("/js/", StringComparison.OrdinalIgnoreCase)
                            || path.StartsWith("/images/", StringComparison.OrdinalIgnoreCase)
                            || path.StartsWith("/_content/", StringComparison.OrdinalIgnoreCase)
                            || path.StartsWith("/_framework/", StringComparison.OrdinalIgnoreCase)
                            || path.StartsWith("/_vs/", StringComparison.OrdinalIgnoreCase)
                            || path.StartsWith("/favicon", StringComparison.OrdinalIgnoreCase)
                            || Path.HasExtension(path))
                        {
                            return;
                        }

                        var existingSid = context.Principal?.FindFirstValue("sid");

                        await SecurityStampValidator.ValidatePrincipalAsync(context);
                        if (context.Principal is null)
                            return;

                        if (!string.IsNullOrWhiteSpace(existingSid)
                            && string.IsNullOrWhiteSpace(context.Principal.FindFirstValue("sid"))
                            && context.Principal.Identity is ClaimsIdentity identity)
                        {
                            identity.AddClaim(new Claim("sid", existingSid));
                            context.ShouldRenew = true;
                        }

                        var sessionId = context.Principal.FindFirstValue("sid");
                        if (string.IsNullOrWhiteSpace(sessionId))
                        {
                            context.RejectPrincipal();
                            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                            return;
                        }

                        var sessionService = context.HttpContext.RequestServices
                            .GetRequiredService<IUserSessionService>();

                        var isValid = await sessionService.IsValidAsync(
                            sessionId,
                            context.HttpContext.RequestAborted);
                        if (!isValid)
                        {
                            context.RejectPrincipal();
                            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                            return;
                        }

                        await sessionService.TouchIfNeededAsync(sessionId, context.HttpContext.RequestAborted);
                    }
                };
            });

        services.AddSingleton<IAuthorizationHandler, PermissionHandler>();
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddAuthorization(AppPolicies.Configure);

        services.AddScoped<IdentitySeeder>();
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IUserContext, UserContext>();
        services.AddScoped<IUserSessionService, UserSessionService>();

        var appName = configuration["DataProtection:ApplicationName"] ?? "FTI-SQMS";
        var keysPath = configuration["DataProtection:KeysDirectory"]
            ?? Path.Combine(environment.ContentRootPath, "App_Data", "keys");
        Directory.CreateDirectory(keysPath);

        services.AddDataProtection()
            .SetApplicationName(appName)
            .PersistKeysToFileSystem(new DirectoryInfo(keysPath))
            .SetDefaultKeyLifetime(TimeSpan.FromDays(90));

        return services;
    }
}