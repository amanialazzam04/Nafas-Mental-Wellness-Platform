using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Nafas.Models;

namespace Nafas.Controllers;

public partial class FamilyController
{
    private static readonly HashSet<string> FamilyLessons = new(StringComparer.Ordinal)
    {
        "wellbeing-basics", "stress-awareness", "active-listening", "supportive-communication",
        "boundaries-privacy", "caregiver-wellbeing", "depression-basics", "anxiety-basics", "crisis-awareness"
    };
    private static readonly HashSet<string> FamilyScenarios = new(StringComparer.Ordinal)
    {
        "depression", "social-withdrawal", "refuses-help", "boundaries",
        "urgent-situations", "anxiety", "professional-help"
    };
    private static readonly HashSet<string> CareActivities = new(StringComparer.Ordinal)
    {
        "water", "rest", "walk", "enjoyment", "connection"
    };

    private async Task<int?> FamilyPersistenceUser()
    {
        if (!TryGetAuthenticatedUserId(out var id) || await FindCurrentFamilyUserAsync(id) is null) return null;
        return id;
    }

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> FamilyLearningData()
    {
        var id = await FamilyPersistenceUser();
        if (id is null) return Forbid();
        var progress = await _db.FamilyLearningProgress.AsNoTracking().Where(x => x.UserId == id)
            .Select(x => new { x.ItemType, x.ItemKey, x.FirstViewedAtUtc, x.LastViewedAtUtc, x.CompletedAtUtc, x.BookmarkedAtUtc }).ToListAsync();
        var attempts = await _db.FamilyPracticeAttempts.AsNoTracking().Where(x => x.UserId == id)
            .OrderByDescending(x => x.StartedAtUtc).Take(100)
            .Select(x => new { x.ClientRequestId, x.ItemKey, x.Mode, x.StartedAtUtc, x.CompletedAtUtc }).ToListAsync();
        var care = await _db.FamilySavedCareActivities.AsNoTracking().Where(x => x.UserId == id)
            .Select(x => new { x.ActivityKey, x.SavedAtUtc, x.CompletedAtUtc }).ToListAsync();
        return Json(new { progress, attempts, care });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateFamilyLesson(string? itemKey, string? operation)
    {
        var id = await FamilyPersistenceUser();
        if (id is null) return Forbid();
        if (itemKey is null || !FamilyLessons.Contains(itemKey) ||
            operation is not ("view" or "complete" or "bookmark" or "unbookmark")) return BadRequest();
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var row = await _db.FamilyLearningProgress.SingleOrDefaultAsync(x => x.UserId == id && x.ItemType == 1 && x.ItemKey == itemKey);
            var now = DateTime.UtcNow;
            if (row is null)
            {
                if (operation == "unbookmark") return Ok();
                row = new FamilyLearningProgress { UserId = id.Value, ItemType = 1, ItemKey = itemKey, CreatedAtUtc = now, UpdatedAtUtc = now };
                _db.FamilyLearningProgress.Add(row);
            }
            if (operation == "view") { row.FirstViewedAtUtc ??= now; row.LastViewedAtUtc = now; }
            if (operation == "complete") row.CompletedAtUtc ??= now;
            if (operation == "bookmark") row.BookmarkedAtUtc ??= now;
            if (operation == "unbookmark") row.BookmarkedAtUtc = null;
            row.UpdatedAtUtc = now;
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Json(new { row.FirstViewedAtUtc, row.LastViewedAtUtc, row.CompletedAtUtc, row.BookmarkedAtUtc });
        }
        catch (DbUpdateConcurrencyException) { return Conflict(); }
        catch (Exception e) when (IsFamilyWriteConflict(e)) { return Conflict(); }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveFamilyPractice(string? itemKey, Guid requestId, byte mode, bool complete)
    {
        var id = await FamilyPersistenceUser();
        if (id is null) return Forbid();
        if (itemKey is null || !FamilyScenarios.Contains(itemKey) || requestId == Guid.Empty || mode is not (1 or 2)) return BadRequest();
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var attempt = await _db.FamilyPracticeAttempts.SingleOrDefaultAsync(x => x.UserId == id && x.ClientRequestId == requestId);
            var now = DateTime.UtcNow;
            if (attempt is not null && (attempt.ItemKey != itemKey || attempt.Mode != mode)) return Conflict();
            if (attempt is null)
            {
                var progress = await _db.FamilyLearningProgress.SingleOrDefaultAsync(x => x.UserId == id && x.ItemType == 2 && x.ItemKey == itemKey);
                if (progress is null)
                {
                    progress = new FamilyLearningProgress { UserId = id.Value, ItemType = 2, ItemKey = itemKey, CreatedAtUtc = now };
                    _db.FamilyLearningProgress.Add(progress);
                }
                progress.FirstViewedAtUtc ??= now; progress.LastViewedAtUtc = now; progress.UpdatedAtUtc = now;
                attempt = new FamilyPracticeAttempt { UserId = id.Value, ItemType = 2, ItemKey = itemKey,
                    ClientRequestId = requestId, Mode = mode, StartedAtUtc = now };
                _db.FamilyPracticeAttempts.Add(attempt);
                await _db.SaveChangesAsync();
            }
            if (complete && attempt.CompletedAtUtc is null)
            {
                attempt.CompletedAtUtc = now;
                var progress = await _db.FamilyLearningProgress.SingleAsync(x => x.UserId == id && x.ItemType == 2 && x.ItemKey == itemKey);
                progress.CompletedAtUtc ??= now; progress.UpdatedAtUtc = now;
                await _db.SaveChangesAsync();
            }
            await tx.CommitAsync();
            return Json(new { attempt.ClientRequestId, attempt.ItemKey, attempt.Mode, attempt.StartedAtUtc, attempt.CompletedAtUtc });
        }
        catch (DbUpdateConcurrencyException) { return Conflict(); }
        catch (Exception e) when (IsFamilyWriteConflict(e)) { return Conflict(); }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateFamilyCare(string? activityKey, string? operation)
    {
        var id = await FamilyPersistenceUser();
        if (id is null) return Forbid();
        if (activityKey is null || !CareActivities.Contains(activityKey) ||
            operation is not ("save" or "complete" or "uncomplete" or "delete")) return BadRequest();
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var row = await _db.FamilySavedCareActivities.SingleOrDefaultAsync(x => x.UserId == id && x.ActivityKey == activityKey);
            if (operation == "delete")
            {
                if (row is not null) _db.FamilySavedCareActivities.Remove(row);
            }
            else
            {
                if (row is null)
                {
                    if (operation != "save") return BadRequest();
                    row = new FamilySavedCareActivity { UserId = id.Value, ActivityKey = activityKey, SavedAtUtc = DateTime.UtcNow };
                    _db.FamilySavedCareActivities.Add(row);
                }
                if (operation == "complete") row.CompletedAtUtc ??= DateTime.UtcNow;
                if (operation == "uncomplete") row.CompletedAtUtc = null;
            }
            await _db.SaveChangesAsync(); await tx.CommitAsync();
            return Ok();
        }
        catch (DbUpdateConcurrencyException) { return Conflict(); }
        catch (Exception e) when (IsFamilyWriteConflict(e)) { return Conflict(); }
    }

    private static bool IsFamilyWriteConflict(Exception e)
    {
        for (Exception? current = e; current is not null; current = current.InnerException)
            if (current is SqlException sql && sql.Number is 1205 or 2601 or 2627) return true;
        return false;
    }
}

