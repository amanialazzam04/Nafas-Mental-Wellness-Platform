namespace Nafas.Models;
public class TherapistSessionRescheduleHistory {
 public long RescheduleId {get;set;} public int SessionId {get;set;}
 public long PreviousProposalId {get;set;} public long ReplacementProposalId {get;set;} public DateTime ChangedAt {get;set;}
}
public class TherapistSettlementAdjustment {
 public long AdjustmentId {get;set;} public long? SettlementId {get;set;} public long OriginalSettlementItemId {get;set;}
 public long RefundId {get;set;} public decimal GrossAdjustment {get;set;} public decimal CommissionAdjustment {get;set;}
 public decimal NetAdjustment {get;set;} public DateTime CreatedAt {get;set;}
}
public class GroupSessionLifecycleHistory {
 public long LifecycleEventId {get;set;} public int GroupSessionId {get;set;} public int ActorUserId {get;set;}
 public string Decision {get;set;}=""; public string? Reason {get;set;} public DateTime ChangedAt {get;set;}
}
