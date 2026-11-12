using Toarnbeike.AppLibrary.Configuration;
using Toarnbeike.AppLibrary.Failures;
using Toarnbeike.AppLibrary.Repositories;
using Toarnbeike.AppLibrary.Snapshots.Implementation;
using Toarnbeike.Results;
using Toarnbeike.Results.Failures;
using Toarnbeike.Results.TestExtensions;

namespace Toarnbeike.AppLibrary.Persistence;

public class JsonZipSnapshotStoreTests
{
    private readonly TestSnapshotReader _reader = new();
    private readonly TestSnapshotWriter _writer = new();
    private readonly IAggregateStore _aggregateStore = Substitute.For<IAggregateStore>();

    [Test]
    public void GetLatestState_ShouldReturnPathOfLatestZip()
    {
        using var directory = new TemporaryDirectory();
        var dataDirectory = CreateDataDirectory(directory);
        var older = Path.Combine(dataDirectory, "state-20260101-120000.zip");
        File.WriteAllText(older, "");
        var latest = Path.Combine(dataDirectory, "state-20260201-120000.zip");
        File.WriteAllText(latest, "");
        File.SetLastWriteTimeUtc(older, new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc));
        File.SetLastWriteTimeUtc(latest, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        File.WriteAllText(Path.Combine(dataDirectory, "state-20260301-120000.txt"), "");
        var store = CreateStore(directory);

        store.GetLatestState().ShouldBe(latest);
    }

    [Test]
    public void GetLatestState_ShouldThrow_WhenNoZipExists()
    {
        using var directory = new TemporaryDirectory();
        CreateDataDirectory(directory);
        var store = CreateStore(directory);

        Should.Throw<InvalidOperationException>(() => store.GetLatestState());
    }

    [Test]
    public void GetLatestState_ShouldThrow_WhenDataDirectoryDoesNotExist()
    {
        using var directory = new TemporaryDirectory();
        var store = CreateStore(directory);

        Should.Throw<DirectoryNotFoundException>(() => store.GetLatestState());
    }

    [Test]
    public void GetState_ShouldCombineDataDirectoryAndIdentifier()
    {
        using var directory = new TemporaryDirectory();
        var store = CreateStore(directory);

        store.GetState("state-20260101-120000.zip")
            .ShouldBe(Path.Combine(directory.Path, "Data", "state-20260101-120000.zip"));
    }

    [Test]
    public void GetAvailableIdentifiers_ShouldReturnOnlyZipFileNames()
    {
        using var directory = new TemporaryDirectory();
        var dataDirectory = CreateDataDirectory(directory);
        File.WriteAllText(Path.Combine(dataDirectory, "first.zip"), "");
        File.WriteAllText(Path.Combine(dataDirectory, "second.zip"), "");
        File.WriteAllText(Path.Combine(dataDirectory, "ignored.txt"), "");
        var nestedDirectory = Path.Combine(dataDirectory, "nested");
        Directory.CreateDirectory(nestedDirectory);
        File.WriteAllText(Path.Combine(nestedDirectory, "nested.zip"), "");
        var store = CreateStore(directory);

        store.GetAvailableIdentifiers().OrderBy(name => name).ShouldBe(["first.zip", "second.zip"]);
    }

    [Test]
    public void GetAvailableIdentifiers_ShouldReturnEmpty_WhenNoZipExists()
    {
        using var directory = new TemporaryDirectory();
        var dataDirectory = CreateDataDirectory(directory);
        File.WriteAllText(Path.Combine(dataDirectory, "ignored.txt"), "");
        var store = CreateStore(directory);

        store.GetAvailableIdentifiers().ShouldBeEmpty();
    }

    [Test]
    public void GetAvailableIdentifiers_ShouldThrow_WhenDataDirectoryDoesNotExist()
    {
        using var directory = new TemporaryDirectory();
        var store = CreateStore(directory);

        Should.Throw<DirectoryNotFoundException>(() => store.GetAvailableIdentifiers().ToArray());
    }

    [Test]
    public async Task Read_ShouldLoadEachCurrentSnapshot()
    {
        using var directory = new TemporaryDirectory();
        var firstDefinition = CreateDefinition(typeof(CurrentSnapshot));
        var secondDefinition = CreateDefinition(typeof(CurrentSnapshot));
        var firstDocument = CreateDocument(typeof(CurrentSnapshot), 2);
        var secondDocument = CreateDocument(typeof(CurrentSnapshot), 2);
        var readResults = new List<SnapshotReadResult>
        {
            new(firstDefinition, firstDocument),
            new(secondDefinition, secondDocument)
        };
        _reader.ReadResult = Result.Success(readResults);
        var store = CreateStore(directory);

        var result = await store.Read("state.zip", _aggregateStore);

        result.ShouldBeSuccess();
        _reader.Identifier.ShouldBe("state.zip");
        firstDefinition.Received(1).LoadSnapshots(_aggregateStore, firstDocument);
        secondDefinition.Received(1).LoadSnapshots(_aggregateStore, secondDocument);
    }

    [Test]
    public async Task Read_ShouldReturnReaderFailure_WithoutLoadingSnapshots()
    {
        using var directory = new TemporaryDirectory();
        var definition = CreateDefinition(typeof(CurrentSnapshot));
        var failure = new ExceptionFailure(new IOException("Read failed"));
        _reader.ReadResult = failure;
        var store = CreateStore(directory, [definition]);

        var result = await store.Read("state.zip", _aggregateStore);

        result.ShouldBeFailureOfType<ExceptionFailure>();
        definition.DidNotReceive().LoadSnapshots(Arg.Any<IAggregateStore>(), Arg.Any<ISnapshotDocument>());
    }

    [Test]
    public async Task Read_ShouldMigrateThroughEachVersion_BeforeLoading()
    {
        using var directory = new TemporaryDirectory();
        var definition = CreateDefinition(typeof(CurrentSnapshot));
        var original = CreateDocument(typeof(OriginalSnapshot), 1);
        var intermediate = CreateDocument(typeof(IntermediateSnapshot), 2);
        var current = CreateDocument(typeof(CurrentSnapshot), 3);
        var firstMigration = CreateMigrator(typeof(OriginalSnapshot), original, intermediate);
        var secondMigration = CreateMigrator(typeof(IntermediateSnapshot), intermediate, current);
        _reader.ReadResult = Result.Success(new List<SnapshotReadResult> { new(definition, original) });
        var store = CreateStore(directory, [definition], [firstMigration, secondMigration]);

        var result = await store.Read("state.zip", _aggregateStore);

        result.ShouldBeSuccess();
        firstMigration.ReceivedDocument.ShouldBeSameAs(original);
        secondMigration.ReceivedDocument.ShouldBeSameAs(intermediate);
        definition.Received(1).LoadSnapshots(_aggregateStore, current);
    }

    [Test]
    public async Task Read_ShouldReturnInvalidSnapshotData_WhenMigrationIsMissing()
    {
        using var directory = new TemporaryDirectory();
        var definition = CreateDefinition(typeof(CurrentSnapshot));
        var original = CreateDocument(typeof(OriginalSnapshot), 1);
        _reader.ReadResult = Result.Success(new List<SnapshotReadResult> { new(definition, original) });
        var store = CreateStore(directory, [definition]);

        var result = await store.Read("state.zip", _aggregateStore);

        var summary = result.ShouldBeFailureOfType<AggregateFailureSummary>();
        var failure = summary.Failures.ShouldHaveSingleItem().ShouldBeOfType<InvalidSnapshotDataFailure>();
        failure.ResourceName.ShouldBe("widgets");
        failure.SchemaVersion.ShouldBe(1);
        definition.DidNotReceive().LoadSnapshots(Arg.Any<IAggregateStore>(), Arg.Any<ISnapshotDocument>());
    }

    [Test]
    public async Task WriteAll_ShouldCreateAndWriteEveryRegisteredSnapshot()
    {
        using var directory = new TemporaryDirectory();
        var firstDefinition = CreateDefinition(typeof(CurrentSnapshot));
        var secondDefinition = CreateDefinition(typeof(CurrentSnapshot));
        var firstDocument = CreateDocument(typeof(CurrentSnapshot), 2);
        var secondDocument = CreateDocument(typeof(CurrentSnapshot), 2);
        firstDefinition.CreateSnapshot(_aggregateStore).Returns(firstDocument);
        secondDefinition.CreateSnapshot(_aggregateStore).Returns(secondDocument);
        var store = CreateStore(directory, [firstDefinition, secondDefinition]);

        var result = await store.WriteAll(_aggregateStore);

        result.ShouldBeSuccess();
        await firstDefinition.Received(1).CreateSnapshot(_aggregateStore);
        await secondDefinition.Received(1).CreateSnapshot(_aggregateStore);
        _writer.CallCount.ShouldBe(1);
        _writer.Documents.ShouldNotBeNull().ShouldBe([firstDocument, secondDocument]);
        _writer.Directory.ShouldBe(Path.Combine(directory.Path, "Data"));
    }

    [Test]
    public async Task WriteAll_ShouldReturnWriterFailure()
    {
        using var directory = new TemporaryDirectory();
        var failure = new ExceptionFailure(new IOException("Write failed"));
        _writer.WriteResult = failure;
        var store = CreateStore(directory);

        var result = await store.WriteAll(_aggregateStore);

        result.ShouldBeFailureOfType<ExceptionFailure>();
        _writer.CallCount.ShouldBe(1);
        _writer.Documents.ShouldNotBeNull().ShouldBeEmpty();
        _writer.Directory.ShouldBe(Path.Combine(directory.Path, "Data"));
    }

    private JsonZipSnapshotStore CreateStore(
        TemporaryDirectory directory,
        ISnapshotDefinition[]? definitions = null,
        ISnapshotMigrator[]? migrators = null)
    {
        var registry = new SnapshotRegistry(definitions ?? [], migrators ?? []);
        var options = Microsoft.Extensions.Options.Options.Create(new ApplicationConfiguration { Directory = directory.Path });
        return new JsonZipSnapshotStore(registry, _reader, _writer, options);
    }

    private static string CreateDataDirectory(TemporaryDirectory directory)
    {
        var path = Path.Combine(directory.Path, "Data");
        Directory.CreateDirectory(path);
        return path;
    }

    private static ISnapshotDefinition CreateDefinition(Type snapshotType)
    {
        var definition = Substitute.For<ISnapshotDefinition>();
        definition.CurrentSnapshotType.Returns(snapshotType);
        return definition;
    }

    private static ISnapshotDocument CreateDocument(Type snapshotType, int version)
    {
        var document = Substitute.For<ISnapshotDocument>();
        document.ResourceName.Returns("widgets");
        document.SchemaVersion.Returns(version);
        document.SnapshotType.Returns(snapshotType);
        return document;
    }

    private static TestSnapshotMigrator CreateMigrator(Type sourceType, ISnapshotDocument source, ISnapshotDocument target)
    {
        return new TestSnapshotMigrator(sourceType, source, target);
    }

    private sealed class TestSnapshotReader : ISnapshotReader
    {
        public Result<List<SnapshotReadResult>> ReadResult { get; set; } = Result.Success(new List<SnapshotReadResult>());
        public string? Identifier { get; private set; }

        public Task<Result<List<SnapshotReadResult>>> Read(string identifier)
        {
            Identifier = identifier;
            return Task.FromResult(ReadResult);
        }
    }

    private sealed class TestSnapshotWriter : ISnapshotWriter
    {
        public Result WriteResult { get; set; } = Result.Success();
        public int CallCount { get; private set; }
        public ISnapshotDocument[]? Documents { get; private set; }
        public string? Directory { get; private set; }

        public Task<Result> Write(ISnapshotDocument[] documents, string directory)
        {
            CallCount++;
            Documents = documents;
            Directory = directory;
            return Task.FromResult(WriteResult);
        }
    }

    private sealed class TestSnapshotMigrator(Type sourceType, ISnapshotDocument source, ISnapshotDocument target) : ISnapshotMigrator
    {
        public Type SourceType => sourceType;
        public Type TargetType => target.SnapshotType;
        public int SourceVersion => source.SchemaVersion;
        public int TargetVersion => target.SchemaVersion;
        public ISnapshotDocument? ReceivedDocument { get; private set; }

        public ISnapshotDocument Migrate(ISnapshotDocument document)
        {
            ReceivedDocument = document;
            return target;
        }
    }

    private sealed class OriginalSnapshot;
    private sealed class IntermediateSnapshot;
    private sealed class CurrentSnapshot;
}
