using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class Article
{
    public int ArticleId { get; set; }

    public string Title { get; set; } = null!;

    public string Slug { get; set; } = null!;

    public string Category { get; set; } = null!;

    public string AuthorName { get; set; } = null!;

    public string? Summary { get; set; }

    public string Content { get; set; } = null!;

    public string Status { get; set; } = null!;

    public DateOnly? PublishedAt { get; set; }

    public int? ImageId { get; set; }

    public virtual Image? Image { get; set; }
}
