using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class TherapistApplicationStatusHistory
{
    public int ApplicationStatusHistoryId { get; set; }

    public int ApplicationId { get; set; }

    public string ApplicationStatus { get; set; } = null!;

    public DateTime ChangedAt { get; set; }

    public int? ChangedByAdminUserId { get; set; }

    public string? ReviewNotes { get; set; }

    public virtual TherapistApplication Application { get; set; } = null!;

    public virtual User? ChangedByAdminUser { get; set; }
}
