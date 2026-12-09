using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class Order
{
    public int OrderId { get; set; }

    public string UserId { get; set; } = null!;

    public DateTime OrderDate { get; set; }

    public string CustomerName { get; set; } = null!;

    public string Phone { get; set; } = null!;

    public string Address { get; set; } = null!;

    public int GovernorateId { get; set; }

    public string? PostalCode { get; set; }

    public string PaymentMethod { get; set; } = null!;

    public string? CardLast4 { get; set; }

    public string? PromoCode { get; set; }

    public decimal Subtotal { get; set; }

    public decimal Discount { get; set; }

    public string Status { get; set; } = null!;

    public decimal ShippingFee { get; set; }

    public decimal? Total { get; set; }

    public virtual Governorate Governorate { get; set; } = null!;

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual ICollection<ProductReview> ProductReviews { get; set; } = new List<ProductReview>();
}
