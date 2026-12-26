using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class TherapistApplication
{
    public int ApplicationId { get; set; }

    public int TherapistUserId { get; set; }

    public int ApplicationNumber { get; set; }

    public string ProfessionalTitle { get; set; } = null!;

    public string Specialization { get; set; } = null!;

    public string? ExperienceSummary { get; set; }

    public DateTime SubmittedAt { get; set; }

    public string? ClinicLocation { get; set; }

    public string? ConsultationFormats { get; set; }

    public string? Languages { get; set; }

    public short? YearsExperience { get; set; }

    public string? Biography { get; set; }

    public virtual ICollection<TherapistApplicationStatusHistory> TherapistApplicationStatusHistories { get; set; } = new List<TherapistApplicationStatusHistory>();

    public virtual ICollection<TherapistCredential> TherapistCredentials { get; set; } = new List<TherapistCredential>();

    public virtual User TherapistUser { get; set; } = null!;
}
