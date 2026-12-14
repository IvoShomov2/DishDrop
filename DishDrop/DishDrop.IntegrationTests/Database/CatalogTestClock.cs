using Microsoft.Extensions.Internal;

namespace DishDrop.IntegrationTests.Database
{
    // Also controls the real in-memory session cache, so expiry tests do not sleep for 30 minutes.
    internal class CatalogTestClock : TimeProvider, ISystemClock
    {
        public DateTimeOffset UtcNow { get; set; } = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow()
        {
            return UtcNow;
        }
    }
}
