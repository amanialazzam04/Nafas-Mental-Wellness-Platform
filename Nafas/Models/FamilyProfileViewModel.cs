using System.ComponentModel.DataAnnotations;

namespace Nafas.Models;

public sealed class FamilyProfileViewModel
{
    [Required(ErrorMessage = "Display name is required.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Display name must be between 2 and 80 characters.")]
    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PreferredLanguage { get; set; } = "ar";

    public bool ReceiveEducationalTips { get; set; }
}
