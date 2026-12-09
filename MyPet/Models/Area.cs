using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class Area
{
    public int AreaId { get; set; }

    public int GovernorateId { get; set; }

    public string Name { get; set; } = null!;

    public virtual Governorate Governorate { get; set; } = null!;

    public virtual ICollection<Provider> Providers { get; set; } = new List<Provider>();
}
