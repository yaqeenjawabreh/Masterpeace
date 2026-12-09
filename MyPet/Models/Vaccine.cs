using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class Vaccine
{
    public int VaccineId { get; set; }

    public string Species { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string ProtectsAgainst { get; set; } = null!;

    public bool IsCore { get; set; }

    public virtual ICollection<ShelterPetVaccination> ShelterPetVaccinations { get; set; } = new List<ShelterPetVaccination>();
}
