using System.Text.Json;
using Toarnbeike.AppLibrary.Failures;
using Toarnbeike.AppLibrary.Snapshots;
using Toarnbeike.AppLibrary.Snapshots.Implementation;
using Toarnbeike.Results.Failures;
using Toarnbeike.Results.TestExtensions;

namespace Toarnbeike.AppLibrary.Persistence;

public class JsonZipSnapshotReaderTests
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Test]
    public async Task Read_ShouldDeserializeRegisteredSnapshots()
    {
        using var directory = new TemporaryDirectory();
        var path = directory.CreateArchive(
            ("widgets.json", """{"schemaVersion":1,"items":[{"name":"first"},{"name":"second"}]}"""),
            ("empty/", null));

        var definition = CreateDefinition();
        var reader = CreateReader(definition);

        var results = (await reader.Read(path)).ShouldBeSuccess();

        results.Count.ShouldBe(1);
        results[0].Definition.ShouldBeSameAs(definition);
        results[0].Document.ResourceName.ShouldBe("widgets");
        results[0].Document.SchemaVersion.ShouldBe(1);
        results[0].Document.SnapshotType.ShouldBe(typeof(WidgetSnapshot));
        results[0].Document.Collection.ShouldBeOfType<WidgetSnapshot[]>()
            .ShouldBe([new WidgetSnapshot("first"), new WidgetSnapshot("second")]);
    }

    [Test]
    public async Task Read_ShouldReturnEmptyList_ForEmptyArchive()
    {
        using var directory = new TemporaryDirectory();
        var reader = CreateReader(CreateDefinition());

        var results = (await reader.Read(directory.CreateArchive())).ShouldBeSuccess();

        results.ShouldBeEmpty();
    }

    [Test]
    public async Task Read_ShouldReturnFailure_ForUnknownResource()
    {
        using var directory = new TemporaryDirectory();
        var path = directory.CreateArchive(
            ("unknown.json", """{"schemaVersion":1,"items":[]}"""));

        var result = await CreateReader(CreateDefinition()).Read(path);

        result.ShouldBeFailureOfType<InvalidSnapshotDataFailure>();
    }

    [Test]
    public async Task Read_ShouldReturnFailure_WhenSchemaVersionIsMissing()
    {
        using var directory = new TemporaryDirectory();
        var path = directory.CreateArchive(("widgets.json", """{"items":[]}"""));

        var result = await CreateReader(CreateDefinition()).Read(path);

        result.ShouldBeFailureOfType<InvalidSnapshotDataFailure>();
    }

    [Test]
    public async Task Read_ShouldReturnFailure_ForUnsupportedSchemaVersion()
    {
        using var directory = new TemporaryDirectory();
        var path = directory.CreateArchive(
            ("widgets.json", """{"schemaVersion":2,"items":[]}"""));

        var result = await CreateReader(CreateDefinition()).Read(path);

        result.ShouldBeFailureOfType<InvalidSnapshotDataFailure>();
    }

    [Test]
    public async Task Read_ShouldReturnFailure_WhenItemsAreNull()
    {
        using var directory = new TemporaryDirectory();
        var path = directory.CreateArchive(
            ("widgets.json", """{"schemaVersion":1,"items":null}"""));

        var result = await CreateReader(CreateDefinition()).Read(path);

        result.ShouldBeFailureOfType<InvalidSnapshotDataFailure>();
    }

    [Test]
    public async Task Read_ShouldReturnExceptionFailure_ForMalformedJson()
    {
        using var directory = new TemporaryDirectory();
        var path = directory.CreateArchive(("widgets.json", "{"));

        var result = await CreateReader(CreateDefinition()).Read(path);

        result.ShouldBeFailureOfType<ExceptionFailure>();
    }

    [Test]
    public async Task Read_ShouldReturnExceptionFailure_WhenArchiveDoesNotExist()
    {
        using var directory = new TemporaryDirectory();

        var result = await CreateReader(CreateDefinition())
            .Read(Path.Combine(directory.Path, "missing.zip"));

        result.ShouldBeFailureOfType<ExceptionFailure>();
    }

    private static ISnapshotDefinition CreateDefinition()
    {
        var definition = Substitute.For<ISnapshotDefinition>();
        definition.ResourceName.Returns("widgets");
        definition.CurrentSchemaVersion.Returns(1);
        definition.CurrentSnapshotType.Returns(typeof(WidgetSnapshot));
        return definition;
    }

    private static JsonZipSnapshotReader CreateReader(ISnapshotDefinition definition)
    {
        var registry = new SnapshotRegistry([definition], []);
        return new JsonZipSnapshotReader(registry, Options);
    }

    public sealed record WidgetSnapshot(string Name) : ISnapshot
    {
        public static int SchemaVersion => 1;
    }
}
