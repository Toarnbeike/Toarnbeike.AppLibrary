using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using Toarnbeike.AppLibrary.DependencyInjection;
using Toarnbeike.AppLibrary.Persistence;

namespace Toarnbeike.AppLibrary;

public static class DependencyInjectionExtensions
{
    /// <summary>
    /// Adds the JSON persistence services to the service collection.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <returns>The current service collection.</returns>
    public static IServiceCollection AddJsonZipPersistence(this IServiceCollection services)
    {
        services.AddSingleton<ISnapshotWriter, JsonZipSnapshotWriter>();
        services.AddSingleton<ISnapshotReader, JsonZipSnapshotReader>();
        services.AddSingleton(sp => new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        });
        services.AddStateManagement<JsonZipSnapshotStore>();
        return services;
    }
}