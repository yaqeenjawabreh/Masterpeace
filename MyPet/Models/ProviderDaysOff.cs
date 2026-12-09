using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class ProviderDaysOff
{
    public int DayOffId { get; set; }

    public int ProviderId { get; set; }

    public DateOnly OffDate { get; set; }

    public string? Reason { get; set; }

    public virtual Provider Provider { get; set; } = null!;
}
