using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Nafas.Data;

namespace Nafas.Services.AiDevelopment;

// Deliberately refuses operational databases. No web endpoint registers this development coordinator.
public sealed class SyntheticDatabaseGuard
{
    public string DatabaseName { get; }
    public SyntheticDatabaseGuard(string databaseName)
    {
        if (databaseName != DemoDatabasePolicy.TherapistDatabase && !Regex.IsMatch(databaseName, @"\ANafasDB_Phase(?:912B|913|914)_Synthetic_[0-9]{8}_[a-f0-9]{8}\z",
                RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)))
            throw new ArgumentException("An exact approved synthetic database name is required.");
        DatabaseName = databaseName;
    }

    public async Task EnsureAsync(NafasDbContext db, CancellationToken ct = default)
    {
        if (DatabaseName == DemoDatabasePolicy.TherapistDatabase)
        {
            await DemoDatabasePolicy.VerifyTherapistTargetAsync(db, ct);
            var schemaReady = await db.Database.SqlQueryRaw<int>("""
                SELECT CASE WHEN OBJECT_ID(N'dbo.AiProcessingConsentEvents', N'U') IS NOT NULL
                  AND OBJECT_ID(N'dbo.AiRequests', N'U') IS NOT NULL THEN 1 ELSE 0 END AS Value
                """).SingleAsync(ct);
            if (schemaReady != 1)
                throw new InvalidOperationException("The approved AI metadata schema is missing from the isolated demo database.");
            return;
        }
        var connection = db.Database.GetDbConnection();
        var settings = new SqlConnectionStringBuilder(connection.ConnectionString);
        var source = settings.DataSource.Split('\\', ',')[0];
        if (!string.Equals(settings.InitialCatalog, DatabaseName, StringComparison.Ordinal) ||
            !(source.Equals(".", StringComparison.OrdinalIgnoreCase) ||
              source.Equals("(local)", StringComparison.OrdinalIgnoreCase) ||
              source.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
              source.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
              source.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Synthetic database identity not verified.");
        await db.Database.OpenConnectionAsync(ct);
        await using var cmd = connection.CreateCommand();
        cmd.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
        cmd.CommandText = "SELECT DB_NAME(), CONVERT(nvarchar(128), SERVERPROPERTY('MachineName'))";
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct) || reader.GetString(0) != DatabaseName ||
            !reader.GetString(1).Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Synthetic database or local server identity mismatch.");
    }
}
