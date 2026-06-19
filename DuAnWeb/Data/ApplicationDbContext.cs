using DuAnWeb.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace DuAnWeb.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<CustomerFeedback> CustomerFeedbacks => Set<CustomerFeedback>();
    public DbSet<CustomerProfile> CustomerProfiles => Set<CustomerProfile>();
    public DbSet<DailyMenuStock> DailyMenuStocks => Set<DailyMenuStock>();
    public DbSet<DiningSession> DiningSessions => Set<DiningSession>();
    public DbSet<MenuCategory> MenuCategories => Set<MenuCategory>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<RestaurantTable> RestaurantTables => Set<RestaurantTable>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("roles");
            entity.HasKey(x => x.RoleId);
            entity.HasIndex(x => x.RoleCode).IsUnique();
            entity.Property(x => x.RoleCode).HasMaxLength(30).IsUnicode(false);
            entity.Property(x => x.RoleName).HasMaxLength(50);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(x => x.UserId);
            entity.HasIndex(x => x.Username).IsUnique();
            entity.Property(x => x.Username).HasMaxLength(50).IsUnicode(false);
            entity.Property(x => x.PasswordHash).HasMaxLength(500).IsUnicode(false);
            entity.Property(x => x.FullName).HasMaxLength(100);
            entity.HasOne(x => x.Role).WithMany(x => x.Users).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("user_roles");
            entity.HasKey(x => new { x.UserId, x.RoleId });
            entity.HasOne(x => x.User).WithMany(x => x.UserRoles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Role).WithMany(x => x.UserRoles).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RestaurantTable>(entity =>
        {
            entity.ToTable("restaurant_tables");
            entity.HasKey(x => x.TableId);
            entity.HasIndex(x => x.TableCode).IsUnique();
            entity.HasIndex(x => x.QrToken).IsUnique();
            entity.Property(x => x.TableCode).HasMaxLength(20).IsUnicode(false);
            entity.Property(x => x.TableName).HasMaxLength(50);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsUnicode(false);
        });

        modelBuilder.Entity<MenuCategory>(entity =>
        {
            entity.ToTable("menu_categories");
            entity.HasKey(x => x.CategoryId);
            entity.HasIndex(x => x.CategoryName).IsUnique();
            entity.Property(x => x.CategoryName).HasMaxLength(100);
        });

        modelBuilder.Entity<MenuItem>(entity =>
        {
            entity.ToTable("menu_items");
            entity.HasKey(x => x.ItemId);
            entity.HasIndex(x => new { x.CategoryId, x.IsActive, x.IsAvailable });
            entity.Property(x => x.ItemName).HasMaxLength(150);
            entity.Property(x => x.Description).HasMaxLength(500);
            entity.Property(x => x.ImageUrl).HasMaxLength(500);
            entity.Property(x => x.Price).HasPrecision(18, 2);
            entity.HasOne(x => x.Category).WithMany(x => x.MenuItems).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.AvailabilityChangedByUser).WithMany(x => x.MenuItems).HasForeignKey(x => x.AvailabilityChangedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<DailyMenuStock>(entity =>
        {
            entity.ToTable("daily_menu_stocks");
            entity.HasKey(x => x.StockId);
            entity.HasIndex(x => new { x.MenuItemId, x.StockDate }).IsUnique();
            entity.HasIndex(x => new { x.StockDate, x.RemainingQuantity });
            entity.Property(x => x.StockDate).HasColumnType("date");
            entity.HasOne(x => x.MenuItem).WithMany(x => x.DailyStocks).HasForeignKey(x => x.MenuItemId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CustomerProfile>(entity =>
        {
            entity.ToTable("customer_profiles");
            entity.HasKey(x => x.CustomerId);
            entity.HasIndex(x => x.PhoneNumber).IsUnique();
            entity.Property(x => x.PhoneNumber).HasMaxLength(20);
            entity.Property(x => x.DisplayName).HasMaxLength(100);
        });

        modelBuilder.Entity<DiningSession>(entity =>
        {
            entity.ToTable("dining_sessions");
            entity.HasKey(x => x.SessionId);
            entity.HasIndex(x => x.SessionCode).IsUnique();
            entity.HasIndex(x => x.TableId).IsUnique().HasFilter("[ClosedAt] IS NULL");
            entity.Property(x => x.SessionCode).HasMaxLength(30).IsUnicode(false);
            entity.Property(x => x.OpenedSource).HasMaxLength(30).IsUnicode(false);
            entity.Property(x => x.Note).HasMaxLength(255);
            entity.Property(x => x.CustomerNameSnapshot).HasMaxLength(100);
            entity.Property(x => x.CustomerPhoneSnapshot).HasMaxLength(20);
            entity.HasOne(x => x.Table).WithMany(x => x.DiningSessions).HasForeignKey(x => x.TableId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Customer).WithMany(x => x.DiningSessions).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("orders");
            entity.HasKey(x => x.OrderId);
            entity.HasIndex(x => new { x.SessionId, x.OrderNo }).IsUnique();
            entity.Property(x => x.OrderSource).HasMaxLength(20).IsUnicode(false);
            entity.HasOne(x => x.Session).WithMany(x => x.Orders).HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("order_items");
            entity.HasKey(x => x.OrderItemId);
            entity.Property(x => x.ItemNameSnapshot).HasMaxLength(150);
            entity.Property(x => x.UnitPriceSnapshot).HasPrecision(18, 2);
            entity.Property(x => x.LineNote).HasMaxLength(255);
            entity.Property(x => x.PrepStatus).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
            entity.HasOne(x => x.Order).WithMany(x => x.OrderItems).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.MenuItem).WithMany(x => x.OrderItems).HasForeignKey(x => x.MenuItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.PreparedByUser).WithMany(x => x.OrderItems).HasForeignKey(x => x.PreparedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Bill>(entity =>
        {
            entity.ToTable("bills");
            entity.HasKey(x => x.BillId);
            entity.HasIndex(x => x.BillCode).IsUnique();
            entity.HasIndex(x => x.SessionId).IsUnique();
            entity.Property(x => x.BillCode).HasMaxLength(30).IsUnicode(false);
            entity.Property(x => x.SubtotalAmount).HasPrecision(18, 2);
            entity.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            entity.Property(x => x.FinalAmount).HasPrecision(18, 2);
            entity.Property(x => x.PaymentStatus).HasConversion<string>().HasMaxLength(30).IsUnicode(false);
            entity.Property(x => x.Note).HasMaxLength(255);
            entity.HasOne(x => x.Session).WithOne(x => x.Bill).HasForeignKey<Bill>(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.CashierUser).WithMany(x => x.Bills).HasForeignKey(x => x.CashierUserId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("payments");
            entity.HasKey(x => x.PaymentId);
            entity.HasIndex(x => x.BillId).IsUnique();
            entity.Property(x => x.PaymentMethod).HasMaxLength(30).IsUnicode(false);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.TransactionRef).HasMaxLength(100);
            entity.Property(x => x.Note).HasMaxLength(255);
            entity.HasOne(x => x.Bill).WithOne(x => x.Payment).HasForeignKey<Payment>(x => x.BillId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.ConfirmedByUser).WithMany(x => x.Payments).HasForeignKey(x => x.ConfirmedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CustomerFeedback>(entity =>
        {
            entity.ToTable("customer_feedbacks");
            entity.HasKey(x => x.FeedbackId);
            entity.Property(x => x.TableNameSnapshot).HasMaxLength(50);
            entity.Property(x => x.CustomerName).HasMaxLength(100);
            entity.Property(x => x.CustomerPhone).HasMaxLength(20);
            entity.Property(x => x.Comment).HasMaxLength(1000);
            entity.HasOne(x => x.Bill).WithMany(x => x.CustomerFeedbacks).HasForeignKey(x => x.BillId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(x => x.Session).WithMany(x => x.CustomerFeedbacks).HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(x => x.Table).WithMany(x => x.CustomerFeedbacks).HasForeignKey(x => x.TableId).OnDelete(DeleteBehavior.SetNull);
        });
    }
}
