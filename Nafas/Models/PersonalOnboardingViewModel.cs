using Microsoft.AspNetCore.Mvc;

namespace Nafas.Models;

public sealed class PersonalOnboardingViewModel
{
    [FromForm(Name = "goal")]
    public List<string> Goals { get; set; } = [];

    [FromForm(Name = "language")]
    public string? PreferredLanguage { get; set; }

    [FromForm(Name = "interest")]
    public List<string> Interests { get; set; } = [];

    [FromForm(Name = "activity")]
    public List<string> Activities { get; set; } = [];

    [FromForm(Name = "supportStyle")]
    public string? SupportStyle { get; set; }

    public bool Skipped { get; set; }
}
