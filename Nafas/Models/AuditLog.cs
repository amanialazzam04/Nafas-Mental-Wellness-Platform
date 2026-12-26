using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class AuditLog
{
    public long AuditLogId { get; set; }

    public int? ActorUserId { get; set; }

    public string ActionCode { get; set; } = null!;

    public string EntityType { get; set; } = null!;

    public string? EntityId { get; set; }

    public string? Reason { get; set; }

    public DateTime OccurredAt { get; set; }

    public virtual User? ActorUser { get; set; }
}
