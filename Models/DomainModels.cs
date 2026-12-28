namespace NearCafeFinder.Models;

public enum UserRole { User, Owner, Admin }
public enum CafeStatus { Pending, Approved, Rejected }

public class AppUser
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; }
    public ICollection<Cafe> Cafes { get; set; } = new List<Cafe>();
}

public class Cafe
{
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public AppUser? Owner { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Phone { get; set; } = "";
    public string OpenTime { get; set; } = "09:00";
    public string CloseTime { get; set; } = "21:00";
    public bool WiFi { get; set; }
    public bool Parking { get; set; }
    public CafeStatus Status { get; set; } = CafeStatus.Pending;
    public ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
    public ICollection<Photo> Photos { get; set; } = new List<Photo>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}

public class MenuItem
{
    public int Id { get; set; }
    public int CafeId { get; set; }
    public Cafe? Cafe { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
}

public class Photo
{
    public int Id { get; set; }
    public int CafeId { get; set; }
    public Cafe? Cafe { get; set; }
    public string FilePath { get; set; } = "";
}

public class Review
{
    public int Id { get; set; }
    public int CafeId { get; set; }
    public Cafe? Cafe { get; set; }
    public int UserId { get; set; }
    public AppUser? User { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = "";
    public string? Reply { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Favourite
{
    public int UserId { get; set; }
    public AppUser? User { get; set; }
    public int CafeId { get; set; }
    public Cafe? Cafe { get; set; }
}
