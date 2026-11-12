using System.IO.Compression;
using System.Text.Json;
using Toarnbeike.AppLibrary.Failures;
using Toarnbeike.AppLibrary.Services;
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

public class JsonZipSnapshotWriterTests
{
    [Test]
    public async Task Write_ShouldCreateArchiveWithSerializedDocuments()
    {
        using var directory = new TemporaryDirectory();
        var target = Path.Combine(directory.Path, "snapshots");
        var clock = Substitute.For<IDateTimeProvider>();
        clock.UtcNow.Returns(new DateTime(2026, 11, 12, 13, 14, 15, DateTimeKind.Utc));

        var writer = new JsonZipSnapshotWriter(new JsonSerializerOptions(JsonSerializerDefaults.Web), clock);
        var first = CreateDocument("widgets", 1, new[] { new Item("one") });
        var second = CreateDocument("gadgets", 2, new[] { new Item("two") });

        var result = await writer.Write([first, second], target);

        result.ShouldBeSuccess();
        var path = Path.Combine(target, "state-20261112-131415.zip");
        File.Exists(path).ShouldBeTrue();

        using var archive = ZipFile.OpenRead(path);
        archive.Entries.Count.ShouldBe(2);
        AssertEntry(archive, "widgets.json", 1, "one");
        AssertEntry(archive, "gadgets.json", 2, "two");
    }

    [Test]
    public async Task Write_ShouldReturnExceptionFailure_WhenDirectoryCannotBeCreated()
    {
        using var directory = new TemporaryDirectory();
        var existingFile = Path.Combine(directory.Path, "file");
        await File.WriteAllTextAsync(existingFile, "not a directory");
        var clock = Substitute.For<IDateTimeProvider>();
        var writer = new JsonZipSnapshotWriter(new JsonSerializerOptions(JsonSerializerDefaults.Web), clock);

        var result = await writer.Write([], existingFile);

        result.ShouldBeFailureOfType<ExceptionFailure>();
    }

    private static ISnapshotDocument CreateDocument(string name, int version, Item[] items)
    {
        var document = Substitute.For<ISnapshotDocument>();
        document.ResourceName.Returns(name);
        document.SchemaVersion.Returns(version);
        document.Collection.Returns(items);
        return document;
    }

    private static void AssertEntry(ZipArchive archive, string name, int version, string itemName)
    {
        var entry = archive.GetEntry(name).ShouldNotBeNull();
        using var stream = entry.Open();
        using var json = JsonDocument.Parse(stream);
        json.RootElement.GetProperty("schemaVersion").GetInt32().ShouldBe(version);
        json.RootElement.GetProperty("items")[0].GetProperty("name").GetString().ShouldBe(itemName);
    }

    public sealed record Item(string Name);
}

internal sealed class TemporaryDirectory : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(
        System.IO.Path.GetTempPath(), $"JsonZipSnapshotTests-{Guid.NewGuid():N}");

    public TemporaryDirectory() => Directory.CreateDirectory(Path);

    public string CreateArchive(params (string Name, string? Content)[] entries)
    {
        var archivePath = System.IO.Path.Combine(Path, $"{Guid.NewGuid():N}.zip");
        using var archive = ZipFile.Open(archivePath, ZipArchiveMode.Create);
        foreach (var (name, content) in entries)
        {
            var entry = archive.CreateEntry(name);
            if (content is not null)
            {
                using var writer = new StreamWriter(entry.Open());
                writer.Write(content);
            }
        }

        return archivePath;
    }

    public void Dispose() => Directory.Delete(Path, recursive: true);
}
