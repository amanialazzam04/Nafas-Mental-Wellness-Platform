using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class TherapistCredential
{
    public int CredentialId { get; set; }

    public int ApplicationId { get; set; }

    public string CredentialType { get; set; } = null!;

    public string CredentialName { get; set; } = null!;

    public string? IssuingOrganization { get; set; }

    public string? CredentialReference { get; set; }

    public DateOnly? IssueDate { get; set; }

    public string? FileReference { get; set; }

    public string? FileName { get; set; }

    public string? ContentType { get; set; }

    public long? FileSizeBytes { get; set; }

    public DateTime UploadedAt { get; set; }

    public virtual TherapistApplication Application { get; set; } = null!;
}
