using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class ProductReview
{
    public int ReviewId { get; set; }

    public int ProductId { get; set; }

    public string UserId { get; set; } = null!;

    public int? OrderId { get; set; }

    public string? OptionText { get; set; }

    public byte Rating { get; set; }

    public string Title { get; set; } = null!;

    public string Body { get; set; } = null!;

    public int HelpfulCount { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public bool? IsVerified { get; set; }

    public virtual Order? Order { get; set; }

    public virtual Product Product { get; set; } = null!;
}
