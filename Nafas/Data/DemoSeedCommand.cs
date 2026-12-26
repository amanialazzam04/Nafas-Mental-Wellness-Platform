using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public static class DemoSeedCommand
{
    public static async Task<int> RunAsync(IServiceProvider services, IWebHostEnvironment env, IConfiguration config)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NafasDbContext>();
        if (!env.IsEnvironment("NafasDemo") || config["Payment:Mode"] != "Demo" ||
            !DemoPaymentOperations.IsDemoDatabase(db) ||
            !DemoPaymentOperations.IsVerifiedDatabase(db,
                await db.Database.SqlQueryRaw<string>("SELECT DB_NAME() AS Value").SingleAsync()))
            return 1;
        var pendingTherapist = DemoDatabasePolicy.IsTherapistConnection(db.Database.GetDbConnection().ConnectionString);
        if (await db.Users.AnyAsync() || await db.SubscriptionPlans.AnyAsync()) { Console.WriteLine("Demo already contains users or plans."); return 1; }
        Console.Write("Type DEMO to create synthetic accounts: ");
        if (Console.ReadLine() != "DEMO") return 1;
        Console.Write("Demo password (12+ characters, hidden): ");
        var password = "";
        while (true)
        {
            var key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace) { if (password.Length > 0) password = password[..^1]; }
            else if (!char.IsControl(key.KeyChar)) password += key.KeyChar;
        }
        Console.WriteLine();
        if (password.Length is < 12 or > 128) return 1;
        var roles = await db.Roles.ToDictionaryAsync(r => r.RoleName, r => r.RoleId);
        if (!new[] { "Personal User", "Family Member", "Therapist", "Admin" }.All(roles.ContainsKey)) return 1;
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if (await db.Users.AnyAsync()) return 1;
        var now = DateTime.UtcNow;
        var hasher = new PasswordHasher<User>();
        async Task<User> Create(string name, string role)
        {
            var u = new User { Email = name + "@demo.example.test", DisplayName = "Demo " + name,
                RoleId = roles[role], AccountStatus = "Active", CreatedAt = now,
                UserProfile = new UserProfile { PreferredLanguage = "en", CreatedAt = now, OnboardingCompletedAt = now } };
            u.PasswordHash = hasher.HashPassword(u, password); db.Users.Add(u); await db.SaveChangesAsync(); return u;
        }
        await Create("personal", "Personal User");
        await Create("family", "Family Member");
        var therapist = await Create("therapist", "Therapist");
        var admin = await Create("admin", "Admin");
        var permissions = await db.AdminPermissions.Where(p => p.PermissionCode != "safety.alerts.review" &&
            p.PermissionCode != "safety.followup.assign" && p.PermissionCode != "safety.family.escalate").ToListAsync();
        foreach (var p in permissions) db.AdminPermissionAssignments.Add(new AdminPermissionAssignment {
            AdminUserId = admin.UserId, PermissionId = p.PermissionId, GrantedByAdminUserId = admin.UserId,
            GrantedAt = now, Reason = "Isolated demonstration setup" });
        var application = new TherapistApplication { TherapistUserId = therapist.UserId, ApplicationNumber = 1,
            ProfessionalTitle = "Demo therapist", Specialization = "Demonstration", ConsultationFormats = "Online",
            SubmittedAt = now };
        db.TherapistApplications.Add(application); await db.SaveChangesAsync();
        // The database trigger creates Pending. The review sandbox leaves it for the Admin UI.
        if (!pendingTherapist)
        {
            var pendingAt = await db.TherapistApplicationStatusHistories
                .Where(h => h.ApplicationId == application.ApplicationId).MaxAsync(h => h.ChangedAt);
            var approvedAt = DateTime.UtcNow;
            if (approvedAt <= pendingAt) approvedAt = pendingAt.AddTicks(1);
            db.TherapistApplicationStatusHistories.Add(new() { ApplicationId = application.ApplicationId,
                ApplicationStatus = "Approved", ChangedByAdminUserId = admin.UserId, ChangedAt = approvedAt, ReviewNotes = "Synthetic demo" });
            db.TherapistProfiles.Add(new() { TherapistUserId = therapist.UserId, IsDirectoryListed = true, AvailabilityStatus = "Available", CreatedAt = now });
        }
        await db.SaveChangesAsync(); await tx.CommitAsync();
        Console.WriteLine("Synthetic demo accounts created. Configure approved demo plans and prices through Admin.");
        return 0;
    }
}
