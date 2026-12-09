using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class ProviderHour
{
    public int ProviderId { get; set; }

    public string DayCode { get; set; } = null!;

    public bool IsOpen { get; set; }

    public TimeOnly OpenTime { get; set; }

    public TimeOnly CloseTime { get; set; }

    public virtual Provider Provider { get; set; } = null!;
}
