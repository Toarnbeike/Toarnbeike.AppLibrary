using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Toarnbeike.AppLibrary.Documents;
using Toarnbeike.AppLibrary.Services;

namespace Toarnbeike.AppLibrary.DependencyInjection;

/// <summary>
/// Registers QuestPDF document generation.
/// </summary>
public static class AddQuestPdfPrintingExtensions
{
    /// <summary>
    /// Registers the QuestPDF implementation as the application's document generator.
    /// </summary>
    public static IServiceCollection AddQuestPdfPrinting(
        this IServiceCollection services,
        QuestPdfLicense license)
    {
        ArgumentNullException.ThrowIfNull(services);
        QuestPdfDocumentGenerator.GetLicenseType(license);
        services.TryAddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<IDocumentGenerator>(serviceProvider =>
            new QuestPdfDocumentGenerator(
                license,
                serviceProvider.GetRequiredService<IDateTimeProvider>()));
        return services;
    }
}
