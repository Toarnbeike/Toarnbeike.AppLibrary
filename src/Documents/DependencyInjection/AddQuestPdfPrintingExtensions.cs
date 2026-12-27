using Microsoft.Extensions.DependencyInjection;
using Toarnbeike.AppLibrary.Documents;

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
        return services.AddSingleton<IDocumentGenerator>(
            new QuestPdfDocumentGenerator(license));
    }
}
