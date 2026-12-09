using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MyPet.Models;

namespace MyPet.Data;

// The second part of ApplicationDbContext (partial class): the relationships between our tables and Identity's
// AspNetUsers, written with the Fluent API. Scaffold-DbContext calls OnModelCreatingPartial at the end of
// OnModelCreating, and never overwrites this file.
public partial class ApplicationDbContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        // ONE-TO-ONE: a login has at most one profile (UserProfiles.UserID is the primary key AND the foreign key).
        // Deleting the login deletes its profile too (ON DELETE CASCADE in the database).
        modelBuilder.Entity<UserProfile>()
            .HasOne(p => p.User)
            .WithOne()
            .HasForeignKey<UserProfile>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // ONE-TO-ONE: a provider has exactly one login (Providers.UserID is UNIQUE in the database)
        modelBuilder.Entity<Provider>()
            .HasOne(p => p.User)
            .WithOne()
            .HasForeignKey<Provider>(p => p.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // ONE-TO-MANY: a user has many pets, orders, reviews ...
        // Restrict = a user who still has rows here can't be deleted (NO ACTION in the database)
        modelBuilder.Entity<Pet>()
            .HasOne(p => p.Owner)
            .WithMany()
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Message>()
            .HasOne(m => m.SenderUser)
            .WithMany()
            .HasForeignKey(m => m.SenderUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<AdoptionRequest>()
            .HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Order>()
            .HasOne(o => o.User)
            .WithMany()
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Wishlist>()
            .HasOne(w => w.User)
            .WithMany()
            .HasForeignKey(w => w.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Review>()
            .HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ProductReview>()
            .HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Aireport>()
            .HasOne(r => r.CreatedByUser)
            .WithMany()
            .HasForeignKey(r => r.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // the cart belongs to the user: deleting the login empties it (ON DELETE CASCADE in the database)
        modelBuilder.Entity<CartItem>()
            .HasOne(c => c.User)
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
