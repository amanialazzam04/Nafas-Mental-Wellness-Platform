using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Nafas.Data;

public static class DemoDatabasePolicy
{
    public const string TherapistDatabase = "NafasDB_Demo_Therapist";
    public const string TherapistApplication = "NafasTherapistDemo";
    public const string PurposeProperty = "NafasDemoPurpose";
    public const string PurposeValue = "TherapistSandbox-v1";

    public static bool IsTherapistDatabase(string? name) =>
        string.Equals(name, TherapistDatabase, StringComparison.Ordinal);

    public static bool IsTherapistConnection(string connectionString)
    {
        try
        {
            var c = new SqlConnectionStringBuilder(connectionString);
            return IsTherapistDatabase(c.InitialCatalog) &&
                c.DataSource == "." && c.IntegratedSecurity &&
                c.Encrypt != SqlConnectionEncryptOption.Optional &&
                string.IsNullOrEmpty(c.UserID) && string.IsNullOrEmpty(c.Password) &&
                string.IsNullOrEmpty(c.AttachDBFilename) && !c.UserInstance &&
                string.IsNullOrEmpty(c.FailoverPartner) && c.ApplicationName == TherapistApplication;
        }
        catch (ArgumentException) { return false; }
    }

    public static bool IsTherapistServer(string? machine, string? instance, bool localDb, string expectedMachine) =>
        !localDb && string.IsNullOrEmpty(instance) && !string.IsNullOrWhiteSpace(machine) &&
        string.Equals(machine, expectedMachine, StringComparison.OrdinalIgnoreCase);

    // Run before starting the sandbox or executing any provisioning command.
    public static async Task VerifyTherapistTargetAsync(NafasDbContext db, CancellationToken cancellationToken = default)
    {
        var connection = db.Database.GetDbConnection();
        if (!IsTherapistConnection(connection.ConnectionString))
            throw new InvalidOperationException("Unexpected therapist demo connection.");
        var opened = connection.State != ConnectionState.Open;
        try
        {
            if (opened) await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
            command.CommandText = """
                SELECT DB_NAME(),
                       CONVERT(nvarchar(128), SERVERPROPERTY('MachineName')),
                       CONVERT(nvarchar(128), SERVERPROPERTY('InstanceName')),
                       COALESCE(CONVERT(int, SERVERPROPERTY('IsLocalDB')), -1),
                       (SELECT CONVERT(nvarchar(128), value) FROM sys.extended_properties
                        WHERE class = 0 AND name = N'NafasDemoPurpose')
                """;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken) ||
                !IsTherapistDatabase(reader.GetString(0)) ||
                !IsTherapistServer(reader.IsDBNull(1) ? null : reader.GetString(1),
                    reader.IsDBNull(2) ? null : reader.GetString(2),
                    reader.GetInt32(3) != 0, Environment.MachineName) ||
                reader.IsDBNull(4) || reader.GetString(4) != PurposeValue)
                throw new InvalidOperationException("Therapist demo server, database or purpose marker was not verified.");
        }
        finally { if (opened) await connection.CloseAsync(); }
    }
}
