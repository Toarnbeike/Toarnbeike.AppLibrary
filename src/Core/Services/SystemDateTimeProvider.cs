namespace Toarnbeike.AppLibrary.Services;

/// <summary>
/// Provides an <see cref="IDateTimeProvider"/> implementation that returns the current system date and time.
/// </summary>
public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
    public DateTimeOffset Now => DateTimeOffset.Now;
    public DateOnly Today => DateOnly.FromDateTime(UtcNow);
}