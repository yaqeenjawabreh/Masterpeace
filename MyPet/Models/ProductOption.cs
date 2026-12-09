using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class ProductOption
{
    public int OptionId { get; set; }

    public int ProductId { get; set; }

    public string OptionName { get; set; } = null!;

    public string Value { get; set; } = null!;

    public decimal? Price { get; set; }

    public byte SortOrder { get; set; }

    public virtual Product Product { get; set; } = null!;
}
