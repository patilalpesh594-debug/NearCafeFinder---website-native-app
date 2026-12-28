using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NearCafeFinder.Models;

namespace NearCafeFinder.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly AppDbContext _db;

    public HomeController(ILogger<HomeController> logger, AppDbContext db)
    {
        _logger = logger;
        _db = db;
    }

    public async Task<IActionResult> Index(double? lat, double? lng, string? area, double minRating = 0,
        bool wifi = false, bool parking = false, bool openNow = false, double maxDistance = 0)
    {
        var cafes = await _db.Cafes.Include(x => x.Reviews).Include(x => x.MenuItems)
            .Where(x => x.Status == CafeStatus.Approved).ToListAsync();
        if (!string.IsNullOrWhiteSpace(area))
            cafes = cafes.Where(x => x.Address.Contains(area, StringComparison.OrdinalIgnoreCase)
                || x.Name.Contains(area, StringComparison.OrdinalIgnoreCase)).ToList();
        if (wifi) cafes = cafes.Where(x => x.WiFi).ToList();
        if (parking) cafes = cafes.Where(x => x.Parking).ToList();
        if (minRating > 0) cafes = cafes.Where(x => x.Reviews.Any() && x.Reviews.Average(r => r.Rating) >= minRating).ToList();

        var now = TimeOnly.FromDateTime(DateTime.Now);
        if (openNow)
        {
            cafes = cafes.Where(x => TimeOnly.TryParse(x.OpenTime, out var open)
                && TimeOnly.TryParse(x.CloseTime, out var close)
                && open <= now && now <= close).ToList();
        }

        var result = cafes.Select(c => new CafeSearchResult
        {
            Cafe = c,
            DistanceKm = lat.HasValue && lng.HasValue ? Haversine(lat.Value, lng.Value, c.Latitude, c.Longitude) : null
        }).Where(x => maxDistance <= 0 || (x.DistanceKm.HasValue && x.DistanceKm.Value <= maxDistance))
        .OrderBy(x => x.DistanceKm ?? double.MaxValue).ToList();
        ViewBag.Lat = lat; ViewBag.Lng = lng; ViewBag.Area = area;
        ViewBag.MinRating = minRating; ViewBag.Wifi = wifi; ViewBag.Parking = parking;
        ViewBag.OpenNow = openNow; ViewBag.MaxDistance = maxDistance;
        return View(result);
    }

    public async Task<IActionResult> Details(int id)
    {
        var cafe = await _db.Cafes.Include(x => x.MenuItems).Include(x => x.Reviews).ThenInclude(x => x.User)
            .FirstOrDefaultAsync(x => x.Id == id && x.Status == CafeStatus.Approved);
        if (cafe == null) return NotFound();
        var userId = HttpContext.Session.GetInt32("UserId");
        ViewBag.IsFavourite = userId.HasValue
            && await _db.Favourites.AnyAsync(x => x.UserId == userId.Value && x.CafeId == id);
        return View(cafe);
    }

    [HttpPost]
    public async Task<IActionResult> Review(int cafeId, int rating, string comment)
    {
        var userId = HttpContext.Session.GetInt32("UserId");
        if (!userId.HasValue) return RedirectToAction("Login", "Account");
        if (rating is < 1 or > 5) return BadRedirect();
        _db.Reviews.Add(new Review { CafeId = cafeId, UserId = userId.Value, Rating = rating, Comment = comment?.Trim() ?? "" });
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = cafeId });
    }

    [HttpPost]
    public async Task<IActionResult> ToggleFavourite(int cafeId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");
        if (!userId.HasValue) return RedirectToAction("Login", "Account");
        var existing = await _db.Favourites.FirstOrDefaultAsync(x => x.UserId == userId.Value && x.CafeId == cafeId);
        if (existing == null) _db.Favourites.Add(new Favourite { UserId = userId.Value, CafeId = cafeId });
        else _db.Favourites.Remove(existing);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = cafeId });
    }

    private IActionResult BadRedirect() => RedirectToAction("Index", "Home");
    private static double Haversine(double lat1, double lon1, double lat2, double lon2)
    {
        const double radiusKm = 6371.0;
        var dLat = (lat2 - lat1) * Math.PI / 180;
        var dLon = (lon2 - lon1) * Math.PI / 180;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
            + Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180)
            * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return radiusKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

