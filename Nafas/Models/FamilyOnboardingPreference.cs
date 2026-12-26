namespace Nafas.Models;

public partial class FamilyOnboardingPreference
{
    public int UserId { get; set; }
    public string? SupportingRole { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
