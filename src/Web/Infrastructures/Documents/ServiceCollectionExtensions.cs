

using FTI.SQMS.Web.Infrastructures.Documents.Generator;
using FTI.SQMS.Web.SharedKernel.Helpers;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.Extensions.Options;
using PdfSharp.Fonts;

namespace FTI.SQMS.Web.Infrastructures.Documents;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDocumentService(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Options binding and validation
        services.AddOptions<DocumentOptions>()
            .Bind(configuration.GetSection(DocumentOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Options unwrapping
        services.AddSingleton(serviceProvider =>
            serviceProvider.GetRequiredService<IOptions<DocumentOptions>>().Value);

        GlobalFontSettings.FontResolver ??= new FileFontResolver();

        services.AddScoped<IQueueReportCsvGenerator, CsvDocumentGenerator>();
        services.AddScoped<IQueueReportPdfGenerator, PdfDocumentGenerator>();

        return services;
    }
}