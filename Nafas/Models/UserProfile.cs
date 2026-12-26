using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class UserProfile
{
    public int UserId { get; set; }

    public string? Phone { get; set; }

    public DateOnly? BirthDate { get; set; }

    public string? Pronouns { get; set; }

    public string? ProfilePhotoFileReference { get; set; }

    public string PreferredLanguage { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? OnboardingCompletedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
