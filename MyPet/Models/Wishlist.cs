using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class Wishlist
{
    public string UserId { get; set; } = null!;

    public int ProductId { get; set; }

    public DateTime AddedAt { get; set; }

    public virtual Product Product { get; set; } = null!;
}
