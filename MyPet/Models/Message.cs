using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class Message
{
    public long MessageId { get; set; }

    public int ConversationId { get; set; }

    public string? SenderUserId { get; set; }

    public string Kind { get; set; } = null!;

    public string? Body { get; set; }

    public DateTime SentAt { get; set; }

    public DateTime? ReadAt { get; set; }

    public int? ImageId { get; set; }

    public virtual Conversation Conversation { get; set; } = null!;

    public virtual Image? Image { get; set; }
}
