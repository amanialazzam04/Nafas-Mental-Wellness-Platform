using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public static class AdminProvisioningCommand
{
    private const string GrantReason = "Initial Admin provisioning — approved individual bootstrap permission";
    private static readonly string[] InitialPermissions =
    [
        "admin.access",
        "admin.permissions.manage",
        "admin.users.manage",
        "therapist.applications.review",
        "therapist.documents.review",
        "pricing.manage",
        "content.manage",
        "finance.manage",
        "reports.analytics.view",
        "family.connections.manage",
        "sessions.consultations.manage",
        "moderation.manage",
        "support.manage",
        "auditlogs.review"
    ];

    public static async Task<int> RunAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NafasDbContext>();
        var hasher = new PasswordHasher<User>();

        Console.WriteLine("Nafas local first Admin provisioning. No public registration or default credentials are used.");
        if (await db.Users.AnyAsync(user => user.Role.RoleName == "Admin"))
        {
            Console.WriteLine("Provisioning stopped: an Admin account already exists.");
            return 1;
        }

        Console.Write("Admin email: ");
        var email = (Console.ReadLine() ?? string.Empty).Trim().ToLowerInvariant();
        if (!new EmailAddressAttribute().IsValid(email) || email.Length > 254)
        {
            Console.WriteLine("Provisioning stopped: enter a valid email address.");
            return 1;
        }
        if (await db.Users.AnyAsync(user => user.Email.ToLower() == email))
        {
            Console.WriteLine("Provisioning stopped: that email is already registered.");
            return 1;
        }

        Console.Write("Admin display name: ");
        var displayName = (Console.ReadLine() ?? string.Empty).Trim();
        if (displayName.Length is < 2 or > 100)
        {
            Console.WriteLine("Provisioning stopped: the display name must be 2 to 100 characters.");
            return 1;
        }

        Console.Write("Password (input hidden): ");
        var password = ReadHidden();
        Console.WriteLine();
        Console.Write("Confirm password (input hidden): ");
        var confirmation = ReadHidden();
        Console.WriteLine();
        if (password != confirmation || !IsStrongPassword(password))
        {
            Console.WriteLine("Provisioning stopped: passwords must match and meet the account password rules.");
            return 1;
        }

        Console.Write("Type YES to create this account and grant the 14 approved individual permissions (Safety Team permissions are excluded): ");
        if (!string.Equals(Console.ReadLine(), "YES", StringComparison.Ordinal))
        {
            Console.WriteLine("Provisioning cancelled; no database changes were made.");
            return 1;
        }

        var adminRoleId = await db.Roles.AsNoTracking().Where(role => role.RoleName == "Admin")
            .Select(role => (int?)role.RoleId).SingleOrDefaultAsync();
        var permissions = await db.AdminPermissions.Where(permission => InitialPermissions.Contains(permission.PermissionCode)).ToListAsync();
        if (adminRoleId is null || permissions.Count != InitialPermissions.Length)
        {
            Console.WriteLine("Provisioning stopped: the Admin role or an approved bootstrap permission is missing.");
            return 1;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        try
        {
            // Recheck inside the transaction to prevent two simultaneous bootstrap commands.
            if (await db.Users.AnyAsync(user => user.RoleId == adminRoleId.Value))
            {
                await transaction.RollbackAsync();
                Console.WriteLine("Provisioning stopped: an Admin account was created by another operation.");
                return 1;
            }

            var now = DateTime.UtcNow;
            var user = new User
            {
                RoleId = adminRoleId.Value,
                Email = email,
                DisplayName = displayName,
                AccountStatus = "Active",
                CreatedAt = now,
                PasswordHash = string.Empty,
                UserProfile = new UserProfile
                {
                    PreferredLanguage = "ar",
                    CreatedAt = now,
                    UpdatedAt = now
                }
            };
            user.PasswordHash = hasher.HashPassword(user, password);
            db.Users.Add(user);
            await db.SaveChangesAsync();

            foreach (var permission in permissions)
            {
                db.AdminPermissionAssignments.Add(new AdminPermissionAssignment
                {
                    AdminUserId = user.UserId,
                    PermissionId = permission.PermissionId,
                    GrantedByAdminUserId = user.UserId,
                    GrantedAt = now,
                    Reason = GrantReason
                });
                db.AuditLogs.Add(new AuditLog
                {
                    ActorUserId = user.UserId,
                    ActionCode = "admin.permission.granted",
                    EntityType = "AdminPermissionAssignment",
                    EntityId = $"AdminUserID={user.UserId};PermissionID={permission.PermissionId}",
                    Reason = GrantReason,
                    OccurredAt = now
                });
            }

            db.AuditLogs.Add(new AuditLog
            {
                ActorUserId = user.UserId,
                ActionCode = "admin.provisioned",
                EntityType = "User",
                EntityId = user.UserId.ToString(),
                Reason = "Initial Admin account created by explicit local operator confirmation.",
                OccurredAt = now
            });
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            Console.WriteLine("Admin provisioning completed. Store the credentials securely; they will not be displayed again.");
            return 0;
        }
        catch (Exception exception) when (exception is DbUpdateException or InvalidOperationException)
        {
            await transaction.RollbackAsync();
            Console.WriteLine("Provisioning failed; all database changes were rolled back. Check the application/database error details without sharing credentials.");
            return 1;
        }
    }

    private static bool IsStrongPassword(string value) => value.Length is >= 12 and <= 128 &&
        value.Any(char.IsLower) && value.Any(char.IsUpper) && value.Any(char.IsDigit) &&
        value.Any(character => !char.IsLetterOrDigit(character));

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
                continue;
            }
            if (!char.IsControl(key.KeyChar)) value.Append(key.KeyChar);
        }
        return value.ToString();
    }
}
