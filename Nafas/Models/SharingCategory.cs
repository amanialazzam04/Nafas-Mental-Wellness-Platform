using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class SharingCategory
{
    public int SharingCategoryId { get; set; }

    public string CategoryName { get; set; } = null!;

    public virtual ICollection<FamilySharingConsentHistory> FamilySharingConsentHistories { get; set; } = new List<FamilySharingConsentHistory>();
}
