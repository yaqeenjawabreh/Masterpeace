using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class ProductSpec
{
    public int SpecId { get; set; }

    public int ProductId { get; set; }

    public string Label { get; set; } = null!;

    public string Value { get; set; } = null!;

    public byte SortOrder { get; set; }

    public virtual Product Product { get; set; } = null!;
}
