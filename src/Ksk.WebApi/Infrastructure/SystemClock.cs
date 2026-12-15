using Ksk.SharedKernel.Abstractions;

namespace Ksk.WebApi.Infrastructure;

internal sealed class SystemClock : IClock
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public DateOnly Today => DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(VietnamOffset).Date);
}
