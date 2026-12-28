global using Microsoft.EntityFrameworkCore;
using NearCafeFinder.Models;
using System.Security.Cryptography;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Cafe> Cafes => Set<Cafe>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Photo> Photos => Set<Photo>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Favourite> Favourites => Set<Favourite>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>().HasIndex(x => x.Email).IsUnique();
        modelBuilder.Entity<Cafe>().HasOne(x => x.Owner).WithMany(x => x.Cafes)
            .HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Review>().HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Favourite>().HasKey(x => new { x.UserId, x.CafeId });
        modelBuilder.Entity<Favourite>().HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Favourite>().HasOne(x => x.Cafe).WithMany()
            .HasForeignKey(x => x.CafeId).OnDelete(DeleteBehavior.Cascade);
    }

    public static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 10000, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
    }

    public static bool VerifyPassword(string password, string encoded)
    {
        var parts = encoded.Split(':');
        if (parts.Length != 2) return false;
        var salt = Convert.FromBase64String(parts[0]);
        var expected = Convert.FromBase64String(parts[1]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 10000, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    public static void Seed(AppDbContext db, IConfiguration configuration)
    {
        if (db.Users.Any()) return;

        var adminPassword = GetSeedPassword(configuration, "AdminPassword");
        var ownerPassword = GetSeedPassword(configuration, "OwnerPassword");
        var userPassword = GetSeedPassword(configuration, "UserPassword");

        var admin = new AppUser { Name = "Admin", Email = "admin@cafe.local", PasswordHash = HashPassword(adminPassword), Role = UserRole.Admin };
        var owner = new AppUser { Name = "Cafe Owner", Email = "owner@cafe.local", PasswordHash = HashPassword(ownerPassword), Role = UserRole.Owner };
        var user = new AppUser { Name = "Demo User", Email = "user@cafe.local", PasswordHash = HashPassword(userPassword), Role = UserRole.User };
        db.Users.AddRange(admin, owner, user);
        db.SaveChanges();

        var cafes = new[]
        {
            new Cafe { OwnerId = owner.Id, Name = "Central Brew", Address = "City Centre", Latitude = 19.0760, Longitude = 72.8777, Phone = "9876543210", WiFi = true, Parking = true, Status = CafeStatus.Approved, OpenTime = "08:00", CloseTime = "22:00" },
            new Cafe { OwnerId = owner.Id, Name = "Garden Cup", Address = "Garden Road", Latitude = 19.0825, Longitude = 72.8840, Phone = "9876543211", WiFi = true, Parking = false, Status = CafeStatus.Approved, OpenTime = "09:00", CloseTime = "20:00" },
            new Cafe { OwnerId = owner.Id, Name = "Pending Corner", Address = "Market Street", Latitude = 19.0900, Longitude = 72.8900, Phone = "9876543212", WiFi = false, Parking = true, Status = CafeStatus.Pending, OpenTime = "10:00", CloseTime = "18:00" }
        };
        db.Cafes.AddRange(cafes);
        db.SaveChanges();
        foreach (var cafe in cafes.Where(x => x.Status == CafeStatus.Approved))
        {
            db.MenuItems.AddRange(
                new MenuItem { CafeId = cafe.Id, Name = "Cappuccino", Price = 180 },
                new MenuItem { CafeId = cafe.Id, Name = "Veg Sandwich", Price = 220 });
            db.Reviews.Add(new Review { CafeId = cafe.Id, UserId = user.Id, Rating = 5, Comment = "Great coffee and friendly staff!" });
        }
        db.SaveChanges();
    }

    private static string GetSeedPassword(IConfiguration configuration, string key)
    {
        var password = configuration[$"SeedUsers:{key}"];
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
        {
            throw new InvalidOperationException(
                $"Set a SeedUsers__{key} environment variable with at least 6 characters before starting the app with an empty database.");
        }

        return password;
    }
}
