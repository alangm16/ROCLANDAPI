using RCD.Web.GuardiaRelevo.Application.Interfaces;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Time;

public class TorreonDateTimeProvider : ITorreonDateTimeProvider
{
    private static readonly TimeZoneInfo TorreonZone =
        TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows() ? "Central Standard Time" : "America/Mexico_City");

    public DateTime NowLocal => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TorreonZone);
    public DateOnly TodayLocal => DateOnly.FromDateTime(NowLocal);
}