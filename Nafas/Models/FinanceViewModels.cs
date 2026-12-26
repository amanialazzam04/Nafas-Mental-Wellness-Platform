namespace Nafas.Models;
public record MessagingAssignment(int AssignmentId,string Status);
public class PlanInput
{
    public string Code {get;set;}="";
    public string Type {get;set;}="";
    public string Period {get;set;}="";
    public decimal Price {get;set;}
    public DateTime From {get;set;}
    public DateTime? To {get;set;}
}
public class CommissionInput
{
    public decimal Percentage {get;set;}
    public DateTime From {get;set;}
    public DateTime? To {get;set;}
    public string Reason {get;set;}="";
}

public record TherapistRevenueRow(long PaymentId, string Source, decimal Amount, decimal Refunds,
    decimal? Commission, decimal? Net, string Currency, string? SettlementStatus);
