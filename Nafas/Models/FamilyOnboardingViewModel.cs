using Microsoft.AspNetCore.Mvc;

namespace Nafas.Models;

public sealed class FamilyOnboardingViewModel
{
    [FromForm(Name = "supportingRole")]
    public string? SupportingRole { get; set; }

    [FromForm(Name = "goal")]
    public List<string> Goals { get; set; } = [];

    public bool Skipped { get; set; }

    public bool SkippedConnection { get; set; }
}
