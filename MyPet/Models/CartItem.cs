using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class CartItem
{
    public int CartItemId { get; set; }

    public string UserId { get; set; } = null!;

    public int ProductId { get; set; }

    public string? OptionText { get; set; }

    public decimal UnitPrice { get; set; }

    public short Quantity { get; set; }

    public DateTime AddedAt { get; set; }

    public virtual Product Product { get; set; } = null!;
}
