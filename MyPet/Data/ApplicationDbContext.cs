using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MyPet.Models;

namespace MyPet.Data;

// Made by Scaffold-DbContext (Database First). Changed by hand after scaffolding:
//   1) ": IdentityDbContext" instead of ": DbContext", so Identity's AspNet* tables are in the same context
//   2) base.OnModelCreating(modelBuilder) at the start of OnModelCreating (Identity configures its tables there)
// If you scaffold again with -Force, make these two changes again.
// The links to the users (IdentityUser) are in ApplicationDbContext.Identity.cs, which scaffolding never overwrites.
public partial class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AdoptionRequest> AdoptionRequests { get; set; }

    public virtual DbSet<Aireport> Aireports { get; set; }

    public virtual DbSet<Area> Areas { get; set; }

    public virtual DbSet<Article> Articles { get; set; }

    public virtual DbSet<Booking> Bookings { get; set; }

    public virtual DbSet<BookingStatusLog> BookingStatusLogs { get; set; }

    public virtual DbSet<CartItem> CartItems { get; set; }

    public virtual DbSet<Category> Categories { get; set; }

    public virtual DbSet<Conversation> Conversations { get; set; }

    public virtual DbSet<Governorate> Governorates { get; set; }

    public virtual DbSet<Image> Images { get; set; }

    public virtual DbSet<Message> Messages { get; set; }

    public virtual DbSet<Order> Orders { get; set; }

    public virtual DbSet<OrderItem> OrderItems { get; set; }

    public virtual DbSet<Pet> Pets { get; set; }

    public virtual DbSet<Product> Products { get; set; }

    public virtual DbSet<ProductOption> ProductOptions { get; set; }

    public virtual DbSet<ProductReview> ProductReviews { get; set; }

    public virtual DbSet<ProductSpec> ProductSpecs { get; set; }

    public virtual DbSet<Provider> Providers { get; set; }

    public virtual DbSet<ProviderDaysOff> ProviderDaysOffs { get; set; }

    public virtual DbSet<ProviderHour> ProviderHours { get; set; }

    public virtual DbSet<Review> Reviews { get; set; }

    public virtual DbSet<ShelterPet> ShelterPets { get; set; }

    public virtual DbSet<ShelterPetVaccination> ShelterPetVaccinations { get; set; }

    public virtual DbSet<UserProfile> UserProfiles { get; set; }

    public virtual DbSet<Vaccine> Vaccines { get; set; }

    public virtual DbSet<Wishlist> Wishlists { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);   // Identity's tables (AspNetUsers, AspNetRoles, ...)

        modelBuilder.Entity<AdoptionRequest>(entity =>
        {
            entity.HasKey(e => e.RequestId);

            entity.HasIndex(e => e.ShelterPetId, "IX_AdoptionRequests_Pet");

            entity.HasIndex(e => new { e.UserId, e.ShelterPetId }, "UQ_AdoptionRequests_User_Pet").IsUnique();

            entity.Property(e => e.RequestId).HasColumnName("RequestID");
            entity.Property(e => e.CloseReason).HasMaxLength(200);
            entity.Property(e => e.ClosedAt).HasPrecision(0);
            entity.Property(e => e.Message).HasMaxLength(500);
            entity.Property(e => e.RequestedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_AdoptionRequests_RequestedAt");
            entity.Property(e => e.ShelterPetId).HasColumnName("ShelterPetID");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("Pending", "DF_AdoptionRequests_Status");
            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.VisitAt).HasPrecision(0);

            entity.HasOne(d => d.ShelterPet).WithMany(p => p.AdoptionRequests)
                .HasForeignKey(d => d.ShelterPetId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AdoptionRequests_ShelterPets");
        });

        modelBuilder.Entity<Aireport>(entity =>
        {
            entity.HasKey(e => e.ReportId);

            entity.ToTable("AIReports");

            entity.Property(e => e.ReportId).HasColumnName("ReportID");
            entity.Property(e => e.AdminNotes).HasMaxLength(500);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_AIReports_CreatedAt");
            entity.Property(e => e.CreatedByUserId)
                .HasMaxLength(450)
                .HasColumnName("CreatedByUserID");
            entity.Property(e => e.Model)
                .HasMaxLength(40)
                .IsUnicode(false);
            entity.Property(e => e.ProviderId).HasColumnName("ProviderID");
            entity.Property(e => e.ReportType)
                .HasMaxLength(12)
                .IsUnicode(false);
            entity.Property(e => e.WrittenBy)
                .HasMaxLength(8)
                .IsUnicode(false);

            entity.HasOne(d => d.Provider).WithMany(p => p.Aireports)
                .HasForeignKey(d => d.ProviderId)
                .HasConstraintName("FK_AIReports_Providers");
        });

        modelBuilder.Entity<Area>(entity =>
        {
            entity.HasIndex(e => new { e.GovernorateId, e.Name }, "UQ_Areas_Gov_Name").IsUnique();

            entity.Property(e => e.AreaId).HasColumnName("AreaID");
            entity.Property(e => e.GovernorateId).HasColumnName("GovernorateID");
            entity.Property(e => e.Name).HasMaxLength(60);

            entity.HasOne(d => d.Governorate).WithMany(p => p.Areas)
                .HasForeignKey(d => d.GovernorateId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Areas_Governorates");
        });

        modelBuilder.Entity<Article>(entity =>
        {
            entity.HasIndex(e => e.Slug, "UQ_Articles_Slug").IsUnique();

            entity.HasIndex(e => e.Title, "UQ_Articles_Title").IsUnique();

            entity.Property(e => e.ArticleId).HasColumnName("ArticleID");
            entity.Property(e => e.AuthorName)
                .HasMaxLength(100)
                .HasDefaultValue("mypet Team", "DF_Articles_Author");
            entity.Property(e => e.Category).HasMaxLength(30);
            entity.Property(e => e.ImageId).HasColumnName("ImageID");
            entity.Property(e => e.Slug)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("Draft", "DF_Articles_Status");
            entity.Property(e => e.Summary).HasMaxLength(300);
            entity.Property(e => e.Title).HasMaxLength(150);

            entity.HasOne(d => d.Image).WithMany(p => p.Articles)
                .HasForeignKey(d => d.ImageId)
                .HasConstraintName("FK_Articles_Images");
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.ToTable(tb =>
                {
                    tb.HasTrigger("trg_Bookings_LockPaidOut");
                    tb.HasTrigger("trg_Bookings_LogStatus");
                });

            entity.HasIndex(e => new { e.ProviderId, e.PayoutStatus, e.BookingDate }, "IX_Bookings_Entitlements").HasFilter("([Status]='Completed')");

            entity.HasIndex(e => e.PetId, "IX_Bookings_PetID");

            entity.HasIndex(e => new { e.ProviderId, e.BookingDate }, "IX_Bookings_Provider_Date");

            entity.Property(e => e.BookingId).HasColumnName("BookingID");
            entity.Property(e => e.CancelReason).HasMaxLength(200);
            entity.Property(e => e.CancelledAt).HasPrecision(0);
            entity.Property(e => e.CancelledBy)
                .HasMaxLength(8)
                .IsUnicode(false);
            entity.Property(e => e.CardLast4)
                .HasMaxLength(4)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_Bookings_CreatedAt");
            entity.Property(e => e.EndTime)
                .HasPrecision(0)
                .HasComputedColumnSql("(dateadd(minute,coalesce([Hours]*(60),[DurationMinutes],(0)),[StartTime]))", false);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.PaidOutAt).HasPrecision(0);
            entity.Property(e => e.PayoutStatus)
                .HasMaxLength(4)
                .IsUnicode(false)
                .HasDefaultValue("Due", "DF_Bookings_Payout");
            entity.Property(e => e.PetId).HasColumnName("PetID");
            entity.Property(e => e.PickupAddress).HasMaxLength(200);
            entity.Property(e => e.ProviderId).HasColumnName("ProviderID");
            entity.Property(e => e.Reason).HasMaxLength(50);
            entity.Property(e => e.SessionType).HasMaxLength(30);
            entity.Property(e => e.StartTime).HasPrecision(0);
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("Confirmed", "DF_Bookings_Status");
            entity.Property(e => e.TotalPrice).HasColumnType("decimal(8, 2)");

            entity.HasOne(d => d.Pet).WithMany(p => p.Bookings)
                .HasForeignKey(d => d.PetId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Bookings_Pets");

            entity.HasOne(d => d.Provider).WithMany(p => p.Bookings)
                .HasForeignKey(d => d.ProviderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Bookings_Providers");
        });

        modelBuilder.Entity<BookingStatusLog>(entity =>
        {
            entity.HasKey(e => e.LogId).IsClustered(false);

            entity.ToTable("BookingStatusLog");

            entity.HasIndex(e => e.ChangedAt, "CIX_BookingStatusLog_ChangedAt").IsClustered();

            entity.HasIndex(e => e.BookingId, "IX_BookingStatusLog_Booking");

            entity.Property(e => e.LogId).HasColumnName("LogID");
            entity.Property(e => e.BookingId).HasColumnName("BookingID");
            entity.Property(e => e.ChangedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_BookingStatusLog_ChangedAt");
            entity.Property(e => e.NewStatus)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.OldStatus)
                .HasMaxLength(10)
                .IsUnicode(false);

            entity.HasOne(d => d.Booking).WithMany(p => p.BookingStatusLogs)
                .HasForeignKey(d => d.BookingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BookingStatusLog_Bookings");
        });

        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.HasIndex(e => new { e.UserId, e.ProductId }, "UQ_CartItems_User_Prod").IsUnique();

            entity.Property(e => e.CartItemId).HasColumnName("CartItemID");
            entity.Property(e => e.AddedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_CartItems_AddedAt");
            entity.Property(e => e.OptionText).HasMaxLength(120);
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(8, 2)");
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.Product).WithMany(p => p.CartItems)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CartItems_Products");
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasIndex(e => e.Name, "UQ_Categories_Name").IsUnique();

            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.Name).HasMaxLength(30);
        });

        modelBuilder.Entity<Conversation>(entity =>
        {
            entity.HasIndex(e => e.BookingId, "UQ_Conversations_Booking").IsUnique();

            entity.Property(e => e.ConversationId).HasColumnName("ConversationID");
            entity.Property(e => e.BookingId).HasColumnName("BookingID");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_Conversations_CreatedAt");

            entity.HasOne(d => d.Booking).WithOne(p => p.Conversation)
                .HasForeignKey<Conversation>(d => d.BookingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Conversations_Bookings");
        });

        modelBuilder.Entity<Governorate>(entity =>
        {
            entity.HasIndex(e => e.Name, "UQ_Governorates_Name").IsUnique();

            entity.Property(e => e.GovernorateId).HasColumnName("GovernorateID");
            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<Image>(entity =>
        {
            entity.Property(e => e.ImageId).HasColumnName("ImageID");
            entity.Property(e => e.ContentType)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_Images_CreatedAt");
            entity.Property(e => e.FileName).HasMaxLength(200);
        });

        modelBuilder.Entity<Message>(entity =>
        {
            entity.HasKey(e => e.MessageId).IsClustered(false);

            entity.HasIndex(e => new { e.ConversationId, e.SentAt }, "CIX_Messages_Conversation_SentAt").IsClustered();

            entity.Property(e => e.MessageId).HasColumnName("MessageID");
            entity.Property(e => e.Body).HasMaxLength(1000);
            entity.Property(e => e.ConversationId).HasColumnName("ConversationID");
            entity.Property(e => e.ImageId).HasColumnName("ImageID");
            entity.Property(e => e.Kind)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasDefaultValue("Text", "DF_Messages_Kind");
            entity.Property(e => e.ReadAt).HasPrecision(0);
            entity.Property(e => e.SenderUserId)
                .HasMaxLength(450)
                .HasColumnName("SenderUserID");
            entity.Property(e => e.SentAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_Messages_SentAt");

            entity.HasOne(d => d.Conversation).WithMany(p => p.Messages)
                .HasForeignKey(d => d.ConversationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Messages_Conversations");

            entity.HasOne(d => d.Image).WithMany(p => p.Messages)
                .HasForeignKey(d => d.ImageId)
                .HasConstraintName("FK_Messages_Images");
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable(tb => tb.HasTrigger("trg_Orders_Cancelled"));

            entity.HasIndex(e => new { e.UserId, e.OrderDate }, "IX_Orders_User_Date");

            entity.Property(e => e.OrderId).HasColumnName("OrderID");
            entity.Property(e => e.Address).HasMaxLength(200);
            entity.Property(e => e.CardLast4)
                .HasMaxLength(4)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.CustomerName).HasMaxLength(100);
            entity.Property(e => e.Discount).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.GovernorateId).HasColumnName("GovernorateID");
            entity.Property(e => e.OrderDate)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_Orders_OrderDate");
            entity.Property(e => e.PaymentMethod)
                .HasMaxLength(4)
                .IsUnicode(false);
            entity.Property(e => e.Phone)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.PostalCode)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.PromoCode)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.ShippingFee).HasColumnType("decimal(6, 2)");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("Processing", "DF_Orders_Status");
            entity.Property(e => e.Subtotal).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.Total)
                .HasComputedColumnSql("(([Subtotal]-[Discount])+[ShippingFee])", false)
                .HasColumnType("decimal(12, 2)");
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.Governorate).WithMany(p => p.Orders)
                .HasForeignKey(d => d.GovernorateId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Orders_Governorates");
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(e => new { e.OrderId, e.ProductId });

            entity.ToTable(tb => tb.HasTrigger("trg_OrderItems_AfterInsert"));

            entity.HasIndex(e => e.ProductId, "IX_OrderItems_ProductID");

            entity.Property(e => e.OrderId).HasColumnName("OrderID");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.LineTotal)
                .HasComputedColumnSql("([Quantity]*[UnitPrice])", false)
                .HasColumnType("decimal(14, 2)");
            entity.Property(e => e.OptionText).HasMaxLength(120);
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(8, 2)");

            entity.HasOne(d => d.Order).WithMany(p => p.OrderItems)
                .HasForeignKey(d => d.OrderId)
                .HasConstraintName("FK_OrderItems_Orders");

            entity.HasOne(d => d.Product).WithMany(p => p.OrderItems)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OrderItems_Products");
        });

        modelBuilder.Entity<Pet>(entity =>
        {
            entity.HasIndex(e => e.OwnerId, "IX_Pets_OwnerID");

            entity.Property(e => e.PetId).HasColumnName("PetID");
            entity.Property(e => e.AgeYears).HasColumnType("decimal(4, 1)");
            entity.Property(e => e.ImageId).HasColumnName("ImageID");
            entity.Property(e => e.Name).HasMaxLength(50);
            entity.Property(e => e.OwnerId).HasColumnName("OwnerID");
            entity.Property(e => e.PetType)
                .HasMaxLength(10)
                .IsUnicode(false);

            entity.HasOne(d => d.Image).WithMany(p => p.Pets)
                .HasForeignKey(d => d.ImageId)
                .HasConstraintName("FK_Pets_Images");
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasIndex(e => e.CategoryId, "IX_Products_Category");

            entity.HasIndex(e => e.Name, "UQ_Products_Name").IsUnique();

            entity.HasIndex(e => e.Sku, "UX_Products_Sku")
                .IsUnique()
                .HasFilter("([Sku] IS NOT NULL)");

            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.AvgRating).HasColumnType("decimal(2, 1)");
            entity.Property(e => e.Brand).HasMaxLength(50);
            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_Products_CreatedAt");
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Highlights).HasMaxLength(600);
            entity.Property(e => e.ImageId).HasColumnName("ImageID");
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.PetType)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.Price).HasColumnType("decimal(8, 2)");
            entity.Property(e => e.Sku)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("Active", "DF_Products_Status");

            entity.HasOne(d => d.Category).WithMany(p => p.Products)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Products_Categories");

            entity.HasOne(d => d.Image).WithMany(p => p.Products)
                .HasForeignKey(d => d.ImageId)
                .HasConstraintName("FK_Products_Images");
        });

        modelBuilder.Entity<ProductOption>(entity =>
        {
            entity.HasKey(e => e.OptionId);

            entity.HasIndex(e => new { e.ProductId, e.SortOrder }, "IX_ProductOptions_Product");

            entity.HasIndex(e => new { e.ProductId, e.OptionName, e.Value }, "UQ_ProductOptions_Value").IsUnique();

            entity.Property(e => e.OptionId).HasColumnName("OptionID");
            entity.Property(e => e.OptionName).HasMaxLength(30);
            entity.Property(e => e.Price).HasColumnType("decimal(8, 2)");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Value).HasMaxLength(50);

            entity.HasOne(d => d.Product).WithMany(p => p.ProductOptions)
                .HasForeignKey(d => d.ProductId)
                .HasConstraintName("FK_ProductOptions_Products");
        });

        modelBuilder.Entity<ProductReview>(entity =>
        {
            entity.HasKey(e => e.ReviewId);

            entity.ToTable(tb => tb.HasTrigger("trg_ProductReviews_Rating"));

            entity.HasIndex(e => new { e.ProductId, e.Status }, "IX_ProductReviews_Product");

            entity.HasIndex(e => new { e.ProductId, e.UserId }, "UQ_ProductReviews_User").IsUnique();

            entity.Property(e => e.ReviewId).HasColumnName("ReviewID");
            entity.Property(e => e.Body).HasMaxLength(1000);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_ProductReviews_CreatedAt");
            entity.Property(e => e.IsVerified).HasComputedColumnSql("(CONVERT([bit],case when [OrderID] IS NULL then (0) else (1) end))", false);
            entity.Property(e => e.OptionText).HasMaxLength(120);
            entity.Property(e => e.OrderId).HasColumnName("OrderID");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("Published", "DF_ProductReviews_Status");
            entity.Property(e => e.Title).HasMaxLength(80);
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.Order).WithMany(p => p.ProductReviews)
                .HasForeignKey(d => d.OrderId)
                .HasConstraintName("FK_ProductReviews_Orders");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductReviews)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductReviews_Products");
        });

        modelBuilder.Entity<ProductSpec>(entity =>
        {
            entity.HasKey(e => e.SpecId);

            entity.HasIndex(e => new { e.ProductId, e.Label }, "UQ_ProductSpecs_Label").IsUnique();

            entity.Property(e => e.SpecId).HasColumnName("SpecID");
            entity.Property(e => e.Label).HasMaxLength(40);
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Value).HasMaxLength(200);

            entity.HasOne(d => d.Product).WithMany(p => p.ProductSpecs)
                .HasForeignKey(d => d.ProductId)
                .HasConstraintName("FK_ProductSpecs_Products");
        });

        modelBuilder.Entity<Provider>(entity =>
        {
            entity.ToTable(tb => tb.HasTrigger("trg_Providers_NoDelete"));

            entity.HasIndex(e => new { e.ProviderType, e.AreaId }, "IX_Providers_Type_Area");

            entity.HasIndex(e => e.UserId, "UQ_Providers_UserID").IsUnique();

            entity.Property(e => e.ProviderId).HasColumnName("ProviderID");
            entity.Property(e => e.About).HasMaxLength(1000);
            entity.Property(e => e.AreaId).HasColumnName("AreaID");
            entity.Property(e => e.AvgRating).HasColumnType("decimal(3, 2)");
            entity.Property(e => e.BusinessName).HasMaxLength(100);
            entity.Property(e => e.ImageId).HasColumnName("ImageID");
            entity.Property(e => e.Phone)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Price).HasColumnType("decimal(8, 2)");
            entity.Property(e => e.ProviderType)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.SlotMinutes).HasDefaultValue((byte)30, "DF_Providers_Slot");
            entity.Property(e => e.Specialty).HasMaxLength(50);
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.Area).WithMany(p => p.Providers)
                .HasForeignKey(d => d.AreaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Providers_Areas");

            entity.HasOne(d => d.Image).WithMany(p => p.Providers)
                .HasForeignKey(d => d.ImageId)
                .HasConstraintName("FK_Providers_Images");
        });

        modelBuilder.Entity<ProviderDaysOff>(entity =>
        {
            entity.HasKey(e => e.DayOffId);

            entity.ToTable("ProviderDaysOff");

            entity.HasIndex(e => new { e.ProviderId, e.OffDate }, "UQ_ProviderDaysOff_Date").IsUnique();

            entity.Property(e => e.DayOffId).HasColumnName("DayOffID");
            entity.Property(e => e.ProviderId).HasColumnName("ProviderID");
            entity.Property(e => e.Reason).HasMaxLength(100);

            entity.HasOne(d => d.Provider).WithMany(p => p.ProviderDaysOffs)
                .HasForeignKey(d => d.ProviderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProviderDaysOff_Providers");
        });

        modelBuilder.Entity<ProviderHour>(entity =>
        {
            entity.HasKey(e => new { e.ProviderId, e.DayCode });

            entity.Property(e => e.ProviderId).HasColumnName("ProviderID");
            entity.Property(e => e.DayCode)
                .HasMaxLength(3)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.CloseTime).HasPrecision(0);
            entity.Property(e => e.IsOpen).HasDefaultValue(true, "DF_ProviderHours_IsOpen");
            entity.Property(e => e.OpenTime).HasPrecision(0);

            entity.HasOne(d => d.Provider).WithMany(p => p.ProviderHours)
                .HasForeignKey(d => d.ProviderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProviderHours_Providers");
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.ToTable(tb => tb.HasTrigger("trg_Reviews_UpdateRating"));

            entity.HasIndex(e => e.ProviderId, "IX_Reviews_ProviderID");

            entity.HasIndex(e => e.BookingId, "UX_Reviews_BookingID")
                .IsUnique()
                .HasFilter("([BookingID] IS NOT NULL)");

            entity.Property(e => e.ReviewId).HasColumnName("ReviewID");
            entity.Property(e => e.BookingId).HasColumnName("BookingID");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_Reviews_CreatedAt");
            entity.Property(e => e.Message).HasMaxLength(1000);
            entity.Property(e => e.ProviderId).HasColumnName("ProviderID");
            entity.Property(e => e.ServiceType)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("Pending", "DF_Reviews_Status");
            entity.Property(e => e.UserId)
                .HasMaxLength(450)
                .HasColumnName("UserID");

            entity.HasOne(d => d.Booking).WithOne(p => p.Review)
                .HasForeignKey<Review>(d => d.BookingId)
                .HasConstraintName("FK_Reviews_Bookings");

            entity.HasOne(d => d.Provider).WithMany(p => p.Reviews)
                .HasForeignKey(d => d.ProviderId)
                .HasConstraintName("FK_Reviews_Providers");
        });

        modelBuilder.Entity<ShelterPet>(entity =>
        {
            entity.HasIndex(e => new { e.ShelterId, e.Status }, "IX_ShelterPets_ShelterID");

            entity.HasIndex(e => e.MicrochipNo, "UX_ShelterPets_Microchip")
                .IsUnique()
                .HasFilter("([MicrochipNo] IS NOT NULL)");

            entity.Property(e => e.ShelterPetId).HasColumnName("ShelterPetID");
            entity.Property(e => e.About).HasMaxLength(1000);
            entity.Property(e => e.AddedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_ShelterPets_AddedAt");
            entity.Property(e => e.Breed).HasMaxLength(50);
            entity.Property(e => e.Coat).HasMaxLength(60);
            entity.Property(e => e.Gender)
                .HasMaxLength(6)
                .IsUnicode(false);
            entity.Property(e => e.GoodWithCats)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("Not tested", "DF_ShelterPets_Cats");
            entity.Property(e => e.GoodWithDogs)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("Not tested", "DF_ShelterPets_Dogs");
            entity.Property(e => e.GoodWithKids)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("Not tested", "DF_ShelterPets_Kids");
            entity.Property(e => e.HealthNotes).HasMaxLength(500);
            entity.Property(e => e.ImageId).HasColumnName("ImageID");
            entity.Property(e => e.MicrochipNo)
                .HasMaxLength(15)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.Name).HasMaxLength(50);
            entity.Property(e => e.PetType)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.ShelterId).HasColumnName("ShelterID");
            entity.Property(e => e.Size)
                .HasMaxLength(6)
                .IsUnicode(false);
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("Available", "DF_ShelterPets_Status");
            entity.Property(e => e.WeightKg).HasColumnType("decimal(4, 1)");

            entity.HasOne(d => d.Image).WithMany(p => p.ShelterPets)
                .HasForeignKey(d => d.ImageId)
                .HasConstraintName("FK_ShelterPets_Images");

            entity.HasOne(d => d.Shelter).WithMany(p => p.ShelterPets)
                .HasForeignKey(d => d.ShelterId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ShelterPets_Providers");
        });

        modelBuilder.Entity<ShelterPetVaccination>(entity =>
        {
            entity.HasKey(e => new { e.ShelterPetId, e.VaccineId });

            entity.Property(e => e.ShelterPetId).HasColumnName("ShelterPetID");
            entity.Property(e => e.VaccineId).HasColumnName("VaccineID");
            entity.Property(e => e.Note).HasMaxLength(150);

            entity.HasOne(d => d.ShelterPet).WithMany(p => p.ShelterPetVaccinations)
                .HasForeignKey(d => d.ShelterPetId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ShelterPetVaccinations_ShelterPets");

            entity.HasOne(d => d.Vaccine).WithMany(p => p.ShelterPetVaccinations)
                .HasForeignKey(d => d.VaccineId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ShelterPetVaccinations_Vaccines");
        });

        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.HasKey(e => e.UserId);

            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_UserProfiles_CreatedAt");
            entity.Property(e => e.FullName).HasMaxLength(100);
            entity.Property(e => e.GovernorateId).HasColumnName("GovernorateID");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("Active", "DF_UserProfiles_Status");

            entity.HasOne(d => d.Governorate).WithMany(p => p.UserProfiles)
                .HasForeignKey(d => d.GovernorateId)
                .HasConstraintName("FK_UserProfiles_Governorates");
        });

        modelBuilder.Entity<Vaccine>(entity =>
        {
            entity.HasIndex(e => new { e.Species, e.Name }, "UQ_Vaccines_Name").IsUnique();

            entity.Property(e => e.VaccineId).HasColumnName("VaccineID");
            entity.Property(e => e.Name).HasMaxLength(40);
            entity.Property(e => e.ProtectsAgainst).HasMaxLength(150);
            entity.Property(e => e.Species)
                .HasMaxLength(10)
                .IsUnicode(false);
        });

        modelBuilder.Entity<Wishlist>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.ProductId }).IsClustered(false);

            entity.ToTable("Wishlist");

            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.AddedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_Wishlist_AddedAt");

            entity.HasOne(d => d.Product).WithMany(p => p.Wishlists)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Wishlist_Products");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
