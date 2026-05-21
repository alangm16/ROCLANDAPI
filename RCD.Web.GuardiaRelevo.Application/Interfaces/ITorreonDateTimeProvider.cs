namespace RCD.Web.GuardiaRelevo.Application.Interfaces;  

public interface ITorreonDateTimeProvider
{
    DateTime NowLocal { get; }
    DateOnly TodayLocal { get; }
}