using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class Review
{
    public int ReviewId { get; set; }

    public string UserId { get; set; } = null!;

    public int? ProviderId { get; set; }

    public int? BookingId { get; set; }

    public string ServiceType { get; set; } = null!;

    public byte Rating { get; set; }

    public string? Message { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual Booking? Booking { get; set; }

    public virtual Provider? Provider { get; set; }
}
