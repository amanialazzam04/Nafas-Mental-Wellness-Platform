using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;

namespace Nafas.Services.SafetyWorkflow;

// This implementation can only be activated against an independently marked synthetic database.
public sealed class SafetyWorkflowGate(IConfiguration configuration)
{
    public bool Enabled { get; } = configuration.GetValue<bool>("SafetyWorkflow:Enabled");
    public async Task VerifyAsync(NafasDbContext db, CancellationToken ct = default)
    {
        if (!Enabled) return;
        // The approved local therapist demonstration uses its existing independent identity gate.
        if (DemoDatabasePolicy.IsTherapistConnection(db.Database.GetDbConnection().ConnectionString))
        {
            await DemoDatabasePolicy.VerifyTherapistTargetAsync(db, ct);
            return;
        }
        var cs = new SqlConnectionStringBuilder(db.Database.GetDbConnection().ConnectionString);
        if (!cs.IntegratedSecurity || cs.DataSource != "." || cs.UserID.Length != 0 ||
            cs.Password.Length != 0 || cs.AttachDBFilename.Length != 0 || cs.UserInstance ||
            cs.FailoverPartner.Length != 0 || !System.Text.RegularExpressions.Regex.IsMatch(
                cs.InitialCatalog, @"^NafasDB_Safety_Synthetic_[0-9]{8}_[a-f0-9]{8}$",
                System.Text.RegularExpressions.RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)))
            throw new InvalidOperationException("A local isolated safety database is required.");
        var connection = db.Database.GetDbConnection();
        var opened = connection.State != System.Data.ConnectionState.Open;
        if (opened) await connection.OpenAsync(ct);
        try
        {
            await using var cmd = connection.CreateCommand();
            cmd.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
            cmd.CommandText = """
                SELECT DB_NAME(), CONVERT(nvarchar(128),SERVERPROPERTY('MachineName')),
                  CONVERT(nvarchar(128),SERVERPROPERTY('InstanceName')),
                  CONVERT(int,SERVERPROPERTY('IsLocalDB')),
                  (SELECT CONVERT(nvarchar(128),value) FROM sys.extended_properties
                   WHERE class=0 AND name=N'NafasSafetyPurpose')
                """;
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct) || r.GetString(0) != cs.InitialCatalog ||
                !r.GetString(1).Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase) ||
                !r.IsDBNull(2) || r.GetInt32(3) != 0 || r.IsDBNull(4) || r.GetString(4) != "SafetySynthetic-v1")
                throw new InvalidOperationException("Safety database identity not verified.");
        }
        finally { if (opened) await connection.CloseAsync(); }
    }
}
