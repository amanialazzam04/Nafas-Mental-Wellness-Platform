using System.Data;
using System.Security.Principal;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

// Local operator recovery only. No HTTP endpoint or caller-supplied account/database.
public static class TherapistDemoAdminRecovery
{
    private const string AdminEmail = "admin@demo.example.test";

    public static async Task<int> RunAsync(IServiceProvider services)
    {
        if (!OperatingSystem.IsWindows() || !Environment.UserInteractive ||
            Console.IsInputRedirected || Console.IsOutputRedirected)
        {
            Console.WriteLine("Recovery requires an interactive Windows console.");
            return 1;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NafasDbContext>();
        try
        {
            await DemoDatabasePolicy.VerifyTherapistTargetAsync(db);
            using var identity = WindowsIdentity.GetCurrent();
            var operatorName = identity.Name;
            if (string.IsNullOrWhiteSpace(operatorName)) return 1;

            await db.Database.OpenConnectionAsync();
            bool authorized;
            try
            {
                await using var command = db.Database.GetDbConnection().CreateCommand();
                command.CommandText = """
                    SELECT CONVERT(nvarchar(128), CONNECTIONPROPERTY('auth_scheme')),
                           ORIGINAL_LOGIN(), SUSER_SNAME(),
                           COALESCE(IS_SRVROLEMEMBER('sysadmin'), 0),
                           COALESCE(IS_ROLEMEMBER('db_owner'), 0)
                    """;
                await using var reader = await command.ExecuteReaderAsync();
                authorized = await reader.ReadAsync() &&
                    (reader.GetString(0) is "NTLM" or "KERBEROS") &&
                    string.Equals(reader.GetString(1), operatorName, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(reader.GetString(2), operatorName, StringComparison.OrdinalIgnoreCase) &&
                    (reader.GetInt32(3) == 1 || reader.GetInt32(4) == 1);
            }
            finally { await db.Database.CloseConnectionAsync(); }
            if (!authorized)
            {
                Console.WriteLine("Recovery requires the current Windows SQL sysadmin or database owner.");
                return 1;
            }

            var exists = await db.Users.AsNoTracking().AnyAsync(u =>
                u.Email == AdminEmail && u.AccountStatus == "Active" && u.Role.RoleName == "Admin");
            if (!exists)
            {
                Console.WriteLine("The expected active synthetic Admin was not found.");
                return 1;
            }
            Console.WriteLine("This resets only the synthetic Admin password and invalidates all therapist-demo sessions.");
            Console.Write("Type RECOVER to continue: ");
            if (Console.ReadLine() != "RECOVER") return 1;
            Console.Write("New password (hidden, 12–128 characters, upper/lower/digit/symbol): ");
            var password = ReadHidden();
            Console.WriteLine();
            Console.Write("Confirm new password (hidden): ");
            var confirmation = ReadHidden();
            Console.WriteLine();
            if (password != confirmation || !IsStrongPassword(password))
            {
                Console.WriteLine("Passwords must match and meet the password rules. No changes made.");
                return 1;
            }

            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var admin = await db.Users.SingleOrDefaultAsync(u =>
                u.Email == AdminEmail && u.AccountStatus == "Active" && u.Role.RoleName == "Admin");
            if (admin is null) return 1;
            admin.PasswordHash = new PasswordHasher<User>().HashPassword(admin, password);
            admin.UpdatedAt = DateTime.UtcNow;
            db.AuditLogs.Add(new AuditLog
            {
                ActionCode = TherapistDemoSessions.RecoveryAction,
                EntityType = "User",
                EntityId = admin.UserId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Reason = $"Local Windows SQL owner recovery by {operatorName}.",
                OccurredAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            Console.WriteLine("Recovery completed. Existing therapist-demo sessions are invalidated.");
            return 0;
        }
        catch (Exception)
        {
            Console.WriteLine("Recovery failed or was refused. No password or connection details were logged.");
            return 1;
        }
    }

    public static bool IsStrongPassword(string value) => value.Length is >= 12 and <= 128 &&
        value.Any(char.IsLower) && value.Any(char.IsUpper) && value.Any(char.IsDigit) &&
        value.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c));

    private static string ReadHidden()
    {
        var value = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace)
            {
                if (value.Length > 0) value.Length--;
            }
            else if (!char.IsControl(key.KeyChar) && value.Length < 129) value.Append(key.KeyChar);
        }
        return value.ToString();
    }
}
