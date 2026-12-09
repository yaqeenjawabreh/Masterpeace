using Microsoft.AspNetCore.Identity;

namespace MyPet.Models;

// Scaffold-DbContext made the Models from the tables, but it skipped the links to AspNetUsers (Identity's table).
// These partial classes add them: each one adds an IdentityUser navigation next to the string id the Model
// already has (for example Pet.OwnerId -> Pet.Owner). Scaffolding again never overwrites this file.
// The relationships themselves (HasOne / WithMany / HasForeignKey) are in Data/ApplicationDbContext.Identity.cs.

public partial class UserProfile
{
    public virtual IdentityUser? User { get; set; }          // UserId: the login this profile belongs to (one-to-one)
}

public partial class Provider
{
    public virtual IdentityUser? User { get; set; }          // UserId: the provider's login (one-to-one)
}

public partial class Pet
{
    public virtual IdentityUser? Owner { get; set; }         // OwnerId: the pet's owner
}

public partial class Message
{
    public virtual IdentityUser? SenderUser { get; set; }    // SenderUserId: who wrote it (null = an event)
}

public partial class AdoptionRequest
{
    public virtual IdentityUser? User { get; set; }          // UserId: the family that sent the request
}

public partial class Order
{
    public virtual IdentityUser? User { get; set; }          // UserId: the customer
}

public partial class Wishlist
{
    public virtual IdentityUser? User { get; set; }          // UserId: who saved the product
}

public partial class Review
{
    public virtual IdentityUser? User { get; set; }          // UserId: who wrote the review
}

public partial class ProductReview
{
    public virtual IdentityUser? User { get; set; }          // UserId: who reviewed the product
}

public partial class Aireport
{
    public virtual IdentityUser? CreatedByUser { get; set; } // CreatedByUserId: the admin who made the report
}

public partial class CartItem
{
    public virtual IdentityUser? User { get; set; }          // UserId: whose cart this line is in
}
