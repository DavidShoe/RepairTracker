using System;
using System.Collections.Generic;

namespace RepairTracker.DBModels;

public partial class Address
{
    public int AddressId { get; set; }

    public string UserId { get; set; } = null!;

    public string? Street { get; set; }

    public string? City { get; set; }

    public string? State { get; set; }

    public string? Zip { get; set; }

    public string? Type { get; set; }

    public string? Phone { get; set; }

    public virtual AspNetUser User { get; set; } = null!;
}
