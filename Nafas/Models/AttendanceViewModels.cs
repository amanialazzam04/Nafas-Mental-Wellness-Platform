namespace Nafas.Models;

public sealed record AttendancePerson(string Label, DateTime? FirstJoin, DateTime? LastLeave,
    TimeSpan VerifiedDuration, int Connections, bool Open, bool Incomplete, bool? Connected);
public sealed record AttendancePage(string Type, DateTimeOffset Start, DateTimeOffset End,
    DateTime? RoomStart, DateTime? RoomEnd, IReadOnlyList<AttendancePerson> People, string ReturnUrl);
