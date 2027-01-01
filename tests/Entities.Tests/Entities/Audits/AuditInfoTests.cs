using Toarnbeike.Functional.TestExtensions;

namespace Toarnbeike.AppLibrary.Entities.Audits;

public class AuditInfoTests
{
    [Test]
    public void Empty_AuditInfo_HasDefaultValues()
    {
        var emptyAuditInfo = AuditInfo.Empty;
        emptyAuditInfo.CreatedAt.ShouldBe(default);
        emptyAuditInfo.CreatedBy.ShouldBeNull();
        emptyAuditInfo.LastModifiedAt.ShouldBeNone();
        emptyAuditInfo.LastModifiedBy.ShouldBeNone();
    }

    [Test]
    public void WithLastModified_ReturnsNewInstance_WithUpdatedLastModifiedInfo()
    {
        var original = AuditInfo.Empty;
        var lastModifiedAt = DateTimeOffset.UtcNow;
        var updated = original.WithLastModified("modifier", lastModifiedAt);

        original.ShouldBe(AuditInfo.Empty);

        updated.LastModifiedAt.ShouldBe(lastModifiedAt);
        updated.LastModifiedBy.ShouldBe("modifier");

        updated.CreatedAt.ShouldBe(default);
        updated.CreatedBy.ShouldBeNull();
    }
}