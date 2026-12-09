using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class Conversation
{
    public int ConversationId { get; set; }

    public int BookingId { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Booking Booking { get; set; } = null!;

    public virtual ICollection<Message> Messages { get; set; } = new List<Message>();
}
