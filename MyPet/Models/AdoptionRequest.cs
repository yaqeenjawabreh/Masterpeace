using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class AdoptionRequest
{
    public int RequestId { get; set; }

    public string UserId { get; set; } = null!;

    public int ShelterPetId { get; set; }

    public string? Message { get; set; }

    public DateTime RequestedAt { get; set; }

    public DateTime? VisitAt { get; set; }

    public string Status { get; set; } = null!;

    public DateTime? ClosedAt { get; set; }

    public string? CloseReason { get; set; }

    public virtual ShelterPet ShelterPet { get; set; } = null!;
}
