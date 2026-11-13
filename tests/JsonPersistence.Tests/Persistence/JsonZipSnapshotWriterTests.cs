using System.IO.Compression;
using System.Text.Json;
using Toarnbeike.AppLibrary.Services;
using Toarnbeike.AppLibrary.Snapshots.Implementation;
using Toarnbeike.Results.Failures;
using Toarnbeike.Results.TestExtensions;

namespace Toarnbeike.AppLibrary.Persistence;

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
