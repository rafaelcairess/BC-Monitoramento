using BCThermal.Core.Models;
using BCThermal.Core.Services;

namespace BCThermal.Tests;

public sealed class HistoryStoreTests
{
    [Fact]
    public async Task StoresNullMeasurementsAndPurgesExpiredRows()
    {
        var path = Path.Combine(Path.GetTempPath(), "bc-thermal-test-" + Guid.NewGuid().ToString("N") + ".sqlite");
        try
        {
            var store = new HistoryStore(path, false);
            var now = DateTimeOffset.UtcNow;
            await store.AppendAsync(new HistoryEntry(now.AddDays(-100), null, null, null,
                null, null, null, null, null, ThermalLevel.Unavailable, false));
            await store.AppendAsync(new HistoryEntry(now, 36, 34, 48,
                7077, null, null, null, 64.1, ThermalLevel.Stable, false));
            var all = await store.QueryAsync(now.AddDays(-110), now.AddMinutes(1));
            Assert.Equal(2, all.Count);
            Assert.Null(all[0].Board1);
            Assert.Null(all[1].Fan2Rpm);
            Assert.Equal(64.1, all[1].PowerWatts);
            var reopened = new HistoryStore(path, false);
            Assert.Equal(2, (await reopened.QueryAsync(now.AddDays(-110), now.AddMinutes(1))).Count);
            Assert.Equal(1, await store.PurgeAsync(90, now));
            Assert.Single(await store.QueryAsync(now.AddDays(-110), now.AddMinutes(1)));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            foreach (var suffix in new[] { "", "-wal", "-shm" })
                if (File.Exists(path + suffix)) File.Delete(path + suffix);
        }
    }

    [Fact]
    public async Task RejectsSimulatedReadingInProductionStore()
    {
        var store = new HistoryStore(Path.Combine(Path.GetTempPath(), "unused-" + Guid.NewGuid() + ".sqlite"), false);
        var entry = new HistoryEntry(DateTimeOffset.UtcNow, 36, null, null,
            null, null, null, null, null, ThermalLevel.Stable, true);
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.AppendAsync(entry));
    }

    [Fact]
    public async Task RetriesAfterTemporaryStorageFailure()
    {
        var root = Path.Combine(Path.GetTempPath(), "bc-thermal-retry-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var blockedDirectory = Path.Combine(root, "history");
        File.WriteAllText(blockedDirectory, "ocupado");
        var store = new HistoryStore(Path.Combine(blockedDirectory, "readings.sqlite"), false);
        var now = DateTimeOffset.UtcNow;
        var row = new HistoryEntry(now, 36, null, null, null, null, null, null, null,
            ThermalLevel.Stable, false);
        try
        {
            await Assert.ThrowsAnyAsync<IOException>(() => store.AppendAsync(row));
            File.Delete(blockedDirectory);
            Directory.CreateDirectory(blockedDirectory);
            await store.AppendAsync(row);
            Assert.Single(await store.QueryAsync(now.AddMinutes(-1), now.AddMinutes(1)));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Directory.Delete(root, true);
        }
    }
}
