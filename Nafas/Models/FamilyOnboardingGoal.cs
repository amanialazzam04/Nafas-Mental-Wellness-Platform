namespace Nafas.Models;

public partial class FamilyOnboardingGoal
{
    public int UserId { get; set; }
    public string GoalCode { get; set; } = null!;
    public DateTime SelectedAt { get; set; }
}
