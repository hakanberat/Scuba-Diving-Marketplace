namespace DiveMarketplace.Services;

public sealed class BusinessClock
{
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _timeZone;

    public BusinessClock(TimeProvider timeProvider, IConfiguration configuration)
    {
        _timeProvider = timeProvider;
        var timeZoneId = configuration["Business:TimeZoneId"];
        if (string.IsNullOrWhiteSpace(timeZoneId))
            throw new InvalidOperationException("Business:TimeZoneId must be configured.");
        _timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
    }

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), _timeZone).DateTime);
    public DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;
}
