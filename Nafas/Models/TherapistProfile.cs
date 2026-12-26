using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class TherapistProfile
{
    public int TherapistUserId { get; set; }

    public bool IsDirectoryListed { get; set; }

    public string AvailabilityStatus { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual User TherapistUser { get; set; } = null!;
}
