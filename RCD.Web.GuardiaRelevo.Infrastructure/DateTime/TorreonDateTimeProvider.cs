using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Time;

public class TorreonDateTimeProvider : ITorreonDateTimeProvider
{
    private readonly IServiceProvider _serviceProvider;
    private int? _cachedOffset;
    private DateTime _lastOffsetFetch;

    public TorreonDateTimeProvider(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    private int GetOffset()
    {
        // Cache por 5 minutos para no leer la BD en cada llamada
        if (_cachedOffset.HasValue && (DateTime.UtcNow - _lastOffsetFetch).TotalMinutes < 5)
            return _cachedOffset.Value;

        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<GuardiaRelevoDbContext>();
        var config = context.ConfiguracionApp.AsNoTracking().FirstOrDefault(c => c.Id == 1);
        var offset = config?.OffsetUTCMinutos ?? -360;

        _cachedOffset = offset;
        _lastOffsetFetch = DateTime.UtcNow;
        return offset;
    }

    public DateTime NowLocal => DateTime.UtcNow.AddMinutes(GetOffset());
    public DateOnly TodayLocal => DateOnly.FromDateTime(NowLocal);
}