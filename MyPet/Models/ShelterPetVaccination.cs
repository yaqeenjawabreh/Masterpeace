using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class ShelterPetVaccination
{
    public int ShelterPetId { get; set; }

    public int VaccineId { get; set; }

    public DateOnly? GivenOn { get; set; }

    public DateOnly? NextDueOn { get; set; }

    public string? Note { get; set; }

    public virtual ShelterPet ShelterPet { get; set; } = null!;

    public virtual Vaccine Vaccine { get; set; } = null!;
}
