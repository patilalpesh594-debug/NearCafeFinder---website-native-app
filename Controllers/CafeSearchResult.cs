namespace NearCafeFinder.Controllers;

public class CafeSearchResult
{
    public NearCafeFinder.Models.Cafe Cafe { get; set; } = null!;
    public double? DistanceKm { get; set; }
}
