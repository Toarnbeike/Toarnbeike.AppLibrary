using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Toarnbeike.AppLibrary.Configuration;
using Toarnbeike.AppLibrary.Persistence;
using Toarnbeike.AppLibrary.Services;
using Toarnbeike.AppLibrary.Snapshots;
using Toarnbeike.AppLibrary.State;

namespace Toarnbeike.AppLibrary;

public class DependencyInjectionExtensionsTests
{
    [Test]
    public void AddJsonZipPersistence_ShouldReturnTheServiceCollection()
    {
        var services = new ServiceCollection();

        var result = services.AddJsonZipPersistence();

        result.ShouldBeSameAs(services);
    }

    [Test]
    public void AddJsonZipPersistence_ShouldRegisterReaderWriterAndStoreAsSingletons()
    {
        var services = CreateServices();
        services.AddJsonZipPersistence();
        using var provider = services.BuildServiceProvider();

        var reader = provider.GetRequiredService<ISnapshotReader>();
        var writer = provider.GetRequiredService<ISnapshotWriter>();
        var store = provider.GetRequiredService<ISnapshotStore>();

        reader.ShouldBeOfType<JsonZipSnapshotReader>();
        writer.ShouldBeOfType<JsonZipSnapshotWriter>();
        store.ShouldBeOfType<JsonZipSnapshotStore>();
        provider.GetRequiredService<ISnapshotReader>().ShouldBeSameAs(reader);
        provider.GetRequiredService<ISnapshotWriter>().ShouldBeSameAs(writer);
        provider.GetRequiredService<ISnapshotStore>().ShouldBeSameAs(store);
    }

    [Test]
    public void AddJsonZipPersistence_ShouldRegisterStateManagement()
    {
        var services = CreateServices();
        services.AddJsonZipPersistence();
        using var provider = services.BuildServiceProvider();

        var manager = provider.GetRequiredService<IApplicationStateManager>();

        provider.GetRequiredService<IApplicationStateManager>().ShouldBeSameAs(manager);
    }

    private static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new JsonSerializerOptions(JsonSerializerDefaults.Web));
        services.AddSingleton(Substitute.For<IDateTimeProvider>());
        services.AddSingleton<IOptions<ApplicationConfiguration>>(
            Microsoft.Extensions.Options.Options.Create(new ApplicationConfiguration { Directory = Path.GetTempPath() }));
        return services;
    }
}
