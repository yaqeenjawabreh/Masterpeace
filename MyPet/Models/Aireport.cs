using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class Aireport
{
    public int ReportId { get; set; }

    public DateOnly PeriodMonth { get; set; }

    public string ReportType { get; set; } = null!;

    public int? ProviderId { get; set; }

    public string WrittenBy { get; set; } = null!;

    public string? Model { get; set; }

    public string? AdminNotes { get; set; }

    public string Content { get; set; } = null!;

    public string CreatedByUserId { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual Provider? Provider { get; set; }
}
