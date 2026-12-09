using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class BookingStatusLog
{
    public int LogId { get; set; }

    public int BookingId { get; set; }

    public string? OldStatus { get; set; }

    public string NewStatus { get; set; } = null!;

    public DateTime ChangedAt { get; set; }

    public virtual Booking Booking { get; set; } = null!;
}
