using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class Pet
{
    public int PetId { get; set; }

    public string OwnerId { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string PetType { get; set; } = null!;

    public decimal? AgeYears { get; set; }

    public int? ImageId { get; set; }

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public virtual Image? Image { get; set; }
}
