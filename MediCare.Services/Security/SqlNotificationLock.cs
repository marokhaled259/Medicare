using MediCare.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Security;

// Serializes background reminder cycles across SQL Server / Azure SQL instances.
// No schema migration. Separate named lock for manual/background retry.
internal sealed class SqlNotificationLock : IAsyncDisposable
{
    private readonly ApplicationDbContext db;
    private readonly string resource;
    private readonly bool opened;
    private SqlNotificationLock(ApplicationDbContext db, string resource, bool opened)
    { this.db = db; this.resource = resource; this.opened = opened; }

    internal static async Task<SqlNotificationLock?> TryAcquireAsync(ApplicationDbContext db, string resource, CancellationToken ct)
    {
        // The unit tests use EF InMemory, not a relational connection.
        if (!db.Database.IsSqlServer()) return new SqlNotificationLock(db, resource, false);
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            await using var cmd = db.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = "DECLARE @r int; EXEC @r = sp_getapplock @Resource = @name, @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 0; SELECT @r;";
            var param = cmd.CreateParameter(); param.ParameterName = "@name"; param.Value = resource; cmd.Parameters.Add(param);
            var result = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
            if (result >= 0) return new SqlNotificationLock(db, resource, true);
            await db.Database.CloseConnectionAsync();
            return null;
        }
        catch { await db.Database.CloseConnectionAsync(); throw; }
    }
    public async ValueTask DisposeAsync()
    {
        if (!opened) return;
        try
        {
            await using var cmd = db.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = "EXEC sp_releaseapplock @Resource = @name, @LockOwner = 'Session';";
            var param = cmd.CreateParameter(); param.ParameterName = "@name"; param.Value = resource; cmd.Parameters.Add(param);
            await cmd.ExecuteNonQueryAsync();
        }
        finally { await db.Database.CloseConnectionAsync(); }
    }
}
