using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class Booking
{
    public int BookingId { get; set; }

    public int PetId { get; set; }

    public int ProviderId { get; set; }

    public DateOnly BookingDate { get; set; }

    public TimeOnly StartTime { get; set; }

    public byte? Hours { get; set; }

    public short? DurationMinutes { get; set; }

    public TimeOnly? EndTime { get; set; }

    public string? SessionType { get; set; }

    public string? Reason { get; set; }

    public string? PickupAddress { get; set; }

    public string? Notes { get; set; }

    public decimal TotalPrice { get; set; }

    public string CardLast4 { get; set; } = null!;

    public string Status { get; set; } = null!;

    public string PayoutStatus { get; set; } = null!;

    public DateTime? PaidOutAt { get; set; }

    public string? CancelledBy { get; set; }

    public string? CancelReason { get; set; }

    public DateTime? CancelledAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<BookingStatusLog> BookingStatusLogs { get; set; } = new List<BookingStatusLog>();

    public virtual Conversation? Conversation { get; set; }

    public virtual Pet Pet { get; set; } = null!;

    public virtual Provider Provider { get; set; } = null!;

    public virtual Review? Review { get; set; }
}
