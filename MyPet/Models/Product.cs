using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class Product
{
    public int ProductId { get; set; }

    public int CategoryId { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public string PetType { get; set; } = null!;

    public decimal Price { get; set; }

    public int Stock { get; set; }

    public string Status { get; set; } = null!;

    public string? Brand { get; set; }

    public string? Sku { get; set; }

    public string? Highlights { get; set; }

    public decimal AvgRating { get; set; }

    public int ReviewCount { get; set; }

    public DateTime CreatedAt { get; set; }

    public int? ImageId { get; set; }

    public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

    public virtual Category Category { get; set; } = null!;

    public virtual Image? Image { get; set; }

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual ICollection<ProductOption> ProductOptions { get; set; } = new List<ProductOption>();

    public virtual ICollection<ProductReview> ProductReviews { get; set; } = new List<ProductReview>();

    public virtual ICollection<ProductSpec> ProductSpecs { get; set; } = new List<ProductSpec>();

    public virtual ICollection<Wishlist> Wishlists { get; set; } = new List<Wishlist>();
}
