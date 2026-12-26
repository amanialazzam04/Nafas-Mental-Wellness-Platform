using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public static class AdminStaffProvisioningCommand
{
    private static readonly PasswordHasher<User> PasswordHasher = new();
    private static readonly HashSet<string> SafetyPermissions = new(StringComparer.Ordinal)
    {
        "safety.alerts.review",
        "safety.followup.assign",
        "safety.family.escalate"
    };

    public static async Task<int> RunAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NafasDbContext>();

        Console.WriteLine("Nafas local additional Admin provisioning. No public provisioning endpoint is used.");
        Console.Write("Authorizing active Admin email: ");
        var authorizerEmail = NormalizeEmail(Console.ReadLine());
        var authorizer = await db.Users.AsNoTracking().Include(user => user.Role)
            .SingleOrDefaultAsync(user => user.Email == authorizerEmail);
        if (authorizer is null || authorizer.AccountStatus != "Active" || authorizer.Role.RoleName != "Admin" ||
            !await HasPermissionManagementAsync(db, authorizer.UserId))
        {
            Console.WriteLine("Provisioning stopped: an active Admin with admin.permissions.manage is required.");
            return 1;
        }

        Console.Write("Authorizing Admin password (input hidden): ");
        var authorizerPassword = ReadHidden();
        Console.WriteLine();
        if (PasswordHasher.VerifyHashedPassword(authorizer, authorizer.PasswordHash, authorizerPassword) == PasswordVerificationResult.Failed)
        {
            Console.WriteLine("Provisioning stopped: the authorizing Admin credentials were not verified.");
            return 1;
        }

        Console.Write("New Admin display name: ");
        var displayName = (Console.ReadLine() ?? string.Empty).Trim();
        if (displayName.Length is < 2 or > 100)
        {
            Console.WriteLine("Provisioning stopped: the display name must be 2 to 100 characters.");
            return 1;
        }

        Console.Write("New Admin email: ");
        var email = NormalizeEmail(Console.ReadLine());
        if (!new EmailAddressAttribute().IsValid(email) || email.Length > 254 ||
            await db.Users.AnyAsync(user => user.Email.ToLower() == email))
        {
            Console.WriteLine("Provisioning stopped: enter a unique valid email address.");
            return 1;
        }

        var availablePermissions = await db.AdminPermissions.AsNoTracking()
            .OrderBy(permission => permission.PermissionCode).ToListAsync();
        if (availablePermissions.Count == 0)
        {
            Console.WriteLine("Provisioning stopped: no permission definitions are available.");
            return 1;
        }

        Console.WriteLine("Select individual permission numbers separated by commas:");
        for (var index = 0; index < availablePermissions.Count; index++)
        {
            Console.WriteLine($"  {index + 1}. {availablePermissions[index].PermissionCode}");
        }

        Console.Write("Permission numbers: ");
        var selectedNumbers = ParseSelection(Console.ReadLine(), availablePermissions.Count);
        if (selectedNumbers is null)
        {
            Console.WriteLine("Provisioning stopped: the permission selection is invalid or contains duplicates.");
            return 1;
        }

        var selectedPermissions = selectedNumbers.Select(number => availablePermissions[number - 1]).ToList();
        var selectedCodes = selectedPermissions.Select(permission => permission.PermissionCode).ToHashSet(StringComparer.Ordinal);
        if (!selectedCodes.Contains("admin.access"))
        {
            Console.WriteLine("Provisioning stopped: admin.access must be explicitly selected for portal access.");
            return 1;
        }

        foreach (var safetyCode in selectedCodes.Where(SafetyPermissions.Contains))
        {
            Console.Write($"Type AUTHORIZE {safetyCode} to assign this Safety Team permission: ");
            if (!string.Equals(Console.ReadLine(), $"AUTHORIZE {safetyCode}", StringComparison.Ordinal))
            {
                Console.WriteLine("Provisioning stopped: Safety Team permission was not explicitly authorized.");
                return 1;
            }
        }

        var permissionReasons = new Dictionary<int, string>();
        foreach (var permission in selectedPermissions)
        {
            Console.Write($"Reason for {permission.PermissionCode}: ");
            var reason = (Console.ReadLine() ?? string.Empty).Trim();
            if (reason.Length is < 1 or > 500)
            {
                Console.WriteLine("Provisioning stopped: every permission requires a reason of 1 to 500 characters.");
                return 1;
            }
            permissionReasons.Add(permission.PermissionId, reason);
        }

        Console.Write("New Admin password (input hidden): ");
        var password = ReadHidden();
        Console.WriteLine();
        Console.Write("Confirm new Admin password (input hidden): ");
        var confirmation = ReadHidden();
        Console.WriteLine();
        if (password != confirmation || !IsStrongPassword(password))
        {
            Console.WriteLine("Provisioning stopped: passwords must match and meet the account password rules.");
            return 1;
        }

        Console.WriteLine($"Create an active Admin account with {selectedPermissions.Count} individual permission assignment(s)?");
        Console.Write("Type YES to confirm: ");
        if (!string.Equals(Console.ReadLine(), "YES", StringComparison.Ordinal))
        {
            Console.WriteLine("Provisioning cancelled; no database changes were made.");
            return 1;
        }

        var adminRoleId = await db.Roles.AsNoTracking().Where(role => role.RoleName == "Admin")
            .Select(role => (int?)role.RoleId).SingleOrDefaultAsync();
        if (adminRoleId is null)
        {
            Console.WriteLine("Provisioning stopped: the Admin role is missing.");
            return 1;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var currentAuthorizer = await db.Users.AsNoTracking().Include(user => user.Role)
                .SingleOrDefaultAsync(user => user.UserId == authorizer.UserId);
            if (currentAuthorizer is null || currentAuthorizer.AccountStatus != "Active" ||
                currentAuthorizer.Role.RoleName != "Admin" ||
                !string.Equals(currentAuthorizer.PasswordHash, authorizer.PasswordHash, StringComparison.Ordinal) ||
                !await HasPermissionManagementAsync(db, currentAuthorizer.UserId))
            {
                await transaction.RollbackAsync();
                Console.WriteLine("Provisioning stopped: the authorizing Admin is no longer active and authorized.");
                return 1;
            }

            if (await db.Users.AnyAsync(user => user.Email.ToLower() == email))
            {
                await transaction.RollbackAsync();
                Console.WriteLine("Provisioning stopped: the email was registered by another operation.");
                return 1;
            }

            var currentPermissions = await db.AdminPermissions
                .Where(permission => selectedCodes.Contains(permission.PermissionCode)).ToListAsync();
            if (currentPermissions.Count != selectedPermissions.Count)
            {
                await transaction.RollbackAsync();
                Console.WriteLine("Provisioning stopped: the permission definitions changed during confirmation.");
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
            user.PasswordHash = PasswordHasher.HashPassword(user, password);
            db.Users.Add(user);
            await db.SaveChangesAsync();

            foreach (var permission in currentPermissions)
            {
                var reason = permissionReasons[permission.PermissionId];
                db.AdminPermissionAssignments.Add(new AdminPermissionAssignment
                {
                    AdminUserId = user.UserId,
                    PermissionId = permission.PermissionId,
                    GrantedByAdminUserId = currentAuthorizer.UserId,
                    GrantedAt = now,
                    Reason = reason
                });
                db.AuditLogs.Add(NewAudit(currentAuthorizer.UserId, "admin.permission.granted",
                    "AdminPermissionAssignment", $"AdminUserID={user.UserId};PermissionID={permission.PermissionId}", reason, now));
            }

            db.AuditLogs.Add(NewAudit(currentAuthorizer.UserId, "admin.provisioned", "User", user.UserId.ToString(),
                "Additional Admin account created through locally authorized provisioning.", now));
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            Console.WriteLine("Additional Admin provisioning completed. Credentials will not be displayed again.");
            return 0;
        }
        catch (Exception exception) when (exception is DbUpdateException or InvalidOperationException)
        {
            await transaction.RollbackAsync();
            Console.WriteLine("Provisioning failed; all database changes were rolled back. Check database status without sharing credentials.");
            return 1;
        }
    }

    private static async Task<bool> HasPermissionManagementAsync(NafasDbContext db, int adminUserId)
    {
        return await db.AdminPermissionAssignments.AsNoTracking().AnyAsync(assignment =>
            assignment.AdminUserId == adminUserId && assignment.RevokedAt == null &&
            assignment.Permission.PermissionCode == "admin.permissions.manage");
    }

    private static List<int>? ParseSelection(string? input, int maximum)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var numbers = new List<int>();
        foreach (var token in input.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (!int.TryParse(token, out var number) || number < 1 || number > maximum || numbers.Contains(number))
                return null;
            numbers.Add(number);
        }
        return numbers.Count == 0 ? null : numbers;
    }

    private static string NormalizeEmail(string? value) => (value ?? string.Empty).Trim().ToLowerInvariant();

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
        var result = value.ToString();
        value.Clear();
        return result;
    }

    private static AuditLog NewAudit(int actorId, string action, string entityType, string? entityId, string reason, DateTime timestamp) => new()
    {
        ActorUserId = actorId,
        ActionCode = action,
        EntityType = entityType,
        EntityId = entityId,
        Reason = reason,
        OccurredAt = timestamp
    };
}
