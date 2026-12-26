using Microsoft.EntityFrameworkCore;
using Nafas.Models;
using System.Globalization;

namespace Nafas.Data;

public static class PersonalWellnessOperations
{
    public static readonly string[] Moods = ["Great", "Good", "Okay", "Low", "Anxious"];
    public static readonly string[] Activities = ["water", "movement", "rest", "connection", "enjoyment"];

    // Accept bounded PNG images only. Validate chunk boundaries and CRC before storing outside wwwroot.
    public static bool IsValidPng(byte[] bytes)
    {
        if(bytes.Length<45 || !bytes.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})) return false;
        int offset=8; bool header=false, data=false;
        while(offset<=bytes.Length-12)
        {
            var length=System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset,4));
            if(length>bytes.Length-offset-12) return false;
            int count=(int)length;
            var type=bytes.AsSpan(offset+4,4);
            if(!header)
            {
                if(!type.SequenceEqual("IHDR"u8) || count!=13) return false;
                uint width=System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset+8,4));
                uint height=System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset+12,4));
                if(width is 0 or > 2048 || height is 0 or > 2048) return false;
                header=true;
            }
            uint crc=0xffffffff;
            foreach(byte value in bytes.AsSpan(offset+4,count+4))
            {
                crc^=value;
                for(int i=0;i<8;i++) crc=(crc&1)!=0 ? (crc>>1)^0xedb88320 : crc>>1;
            }
            uint expected=System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset+8+count,4));
            if((crc^0xffffffff)!=expected) return false;
            if(type.SequenceEqual("IDAT"u8) && count>0) data=true;
            offset+=count+12;
            if(type.SequenceEqual("IEND"u8)) return count==0 && data && offset==bytes.Length;
        }
        return false;
    }
    public static DateTime JordanNow()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone);
    }

    public static async Task<bool> ActiveAsync(NafasDbContext db, int id) =>
        await db.Users.AsNoTracking().AnyAsync(u => u.UserId == id && u.AccountStatus == "Active" && u.Role.RoleName == "Personal User");

    public static async Task<bool> AddMoodAsync(NafasDbContext db, int id, string? mood, string? reflection)
    {
        if (!Moods.Contains(mood) || reflection?.Length > 1000) return false;
        var normalized = string.IsNullOrWhiteSpace(reflection) ? null : reflection.Trim();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        // Serialize submissions for this user so concurrent retries cannot insert identical entries.
        var user = await db.Users.FromSqlInterpolated($"SELECT * FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE UserID={id}")
            .AsNoTracking().SingleOrDefaultAsync();
        if (user is null || !await ActiveAsync(db,id)) return false;
        var now = DateTime.UtcNow;
        var cutoff = now.AddSeconds(-5);
        if (!await db.MoodEntries.AnyAsync(m => m.UserId == id && m.MoodValue == mood &&
                m.Reflection == normalized && m.RecordedAt >= cutoff && m.RecordedAt <= now))
        {
            db.MoodEntries.Add(new MoodEntry { UserId=id, MoodValue=mood!, Reflection=normalized, RecordedAt=now });
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        return true;
    }

    public static async Task<bool> SetActivityAsync(NafasDbContext db, int id, string? name, bool completed)
    {
        if (!Activities.Contains(name) || !await ActiveAsync(db,id)) return false;
        var day=DateOnly.FromDateTime(JordanNow());
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var row=await db.ActivityEntries.FromSqlInterpolated($"SELECT * FROM dbo.ActivityEntries WITH (UPDLOCK,HOLDLOCK) WHERE UserID={id} AND ActivityDate={day} AND ActivityName={name!}").SingleOrDefaultAsync();
        if(row is null && !completed) { await tx.CommitAsync(); return true; }
        if(row is null) {
            row=new ActivityEntry { UserId=id, ActivityName=name!, ActivityDate=day, RecordedAt=DateTime.UtcNow };
            db.ActivityEntries.Add(row);
        }
        if(row.IsCompleted != completed) { row.IsCompleted=completed; row.CompletedAt=completed?DateTime.UtcNow:null; }
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }

    public static async Task<PersonalWellnessSnapshot> SnapshotAsync(NafasDbContext db,int id)
    {
        var moods=await db.MoodEntries.AsNoTracking().Where(m=>m.UserId==id)
            .OrderByDescending(m=>m.RecordedAt).ThenByDescending(m=>m.MoodEntryId)
            .Select(m=>new MoodSnapshot(m.MoodValue,m.RecordedAt)).Take(100).ToListAsync();
        var day=DateOnly.FromDateTime(JordanNow());
        var activities=await db.ActivityEntries.AsNoTracking().Where(a=>a.UserId==id && a.ActivityDate==day)
            .Select(a=>new {a.ActivityName,a.IsCompleted}).ToListAsync();
        return new PersonalWellnessSnapshot(moods,activities.Where(a=>a.IsCompleted).Select(a=>a.ActivityName).Distinct().ToList(),
            await db.MoodEntries.AsNoTracking().Where(m=>m.UserId==id && m.RecordedAt>=DateTime.UtcNow.AddDays(-7))
                .GroupBy(m=>m.MoodValue).Select(g=>new MoodCount(g.Key,g.Count())).ToListAsync());
    }
}
public record MoodSnapshot(string Mood, DateTime RecordedAt);
public record MoodCount(string Mood, int Count);
public record PersonalWellnessSnapshot(List<MoodSnapshot> Moods,List<string> CompletedActivities,List<MoodCount> LastSevenDays);

public record PersonalSessionSnapshot(string Therapist, DateTimeOffset Start);
