using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NearCafeFinder.Models;
using NearCafeFinder.Services;

namespace NearCafeFinder.Controllers;

public class OwnerController : Controller
{
    private readonly AppDbContext _db;
    private readonly AddressGeocoder _geocoder;
    private readonly ILogger<OwnerController> _logger;

    public OwnerController(AppDbContext db, AddressGeocoder geocoder, ILogger<OwnerController> logger)
    {
        _db = db;
        _geocoder = geocoder;
        _logger = logger;
    }
    private bool IsOwner => HttpContext.Session.GetString("UserRole") == nameof(UserRole.Owner);

    public async Task<IActionResult> Index()
    {
        if (!IsOwner) return RedirectToAction("Login", "Account");
        var ownerId = HttpContext.Session.GetInt32("UserId");
        var cafes = await _db.Cafes.Include(x => x.MenuItems).Include(x => x.Reviews)
            .Where(x => x.OwnerId == ownerId).ToListAsync();
        return View(cafes);
    }

    [HttpPost]
    public async Task<IActionResult> SaveCafe(Cafe cafe, CancellationToken cancellationToken)
    {
        if (!IsOwner) return RedirectToAction("Login", "Account");
        var ownerId = HttpContext.Session.GetInt32("UserId")!.Value;

        if (string.IsNullOrWhiteSpace(cafe.Address))
        {
            TempData["CafeError"] = "Enter the cafe's full address, including city or state.";
            return RedirectToAction(nameof(Index));
        }

        (double Latitude, double Longitude)? coordinates;
        try
        {
            coordinates = await _geocoder.FindCoordinatesAsync(cafe.Address, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Unable to look up cafe coordinates for the submitted address.");
            TempData["CafeError"] = "We couldn't look up that address right now. Please try again.";
            return RedirectToAction(nameof(Index));
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Cafe address lookup timed out.");
            TempData["CafeError"] = "Address lookup timed out. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        if (!coordinates.HasValue)
        {
            TempData["CafeError"] = "We couldn't find that address. Please include the city and state and try again.";
            return RedirectToAction(nameof(Index));
        }

        cafe.Latitude = coordinates.Value.Latitude;
        cafe.Longitude = coordinates.Value.Longitude;
        cafe.OwnerId = ownerId; cafe.Status = CafeStatus.Pending;
        if (cafe.Id == 0) _db.Cafes.Add(cafe);
        else
        {
            var existing = await _db.Cafes.FindAsync(cafe.Id);
            if (existing == null || existing.OwnerId != ownerId) return NotFound();
            existing.Name = cafe.Name; existing.Address = cafe.Address;
            existing.Latitude = cafe.Latitude; existing.Longitude = cafe.Longitude;
            existing.Phone = cafe.Phone; existing.OpenTime = cafe.OpenTime;
            existing.CloseTime = cafe.CloseTime; existing.WiFi = cafe.WiFi;
            existing.Parking = cafe.Parking; existing.Status = CafeStatus.Pending;
        }
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> AddMenu(int cafeId, string name, decimal price)
    {
        if (!IsOwner) return RedirectToAction("Login", "Account");
        var ownerId = HttpContext.Session.GetInt32("UserId");
        var cafe = await _db.Cafes.FirstOrDefaultAsync(x => x.Id == cafeId && x.OwnerId == ownerId);
        if (cafe == null) return NotFound();
        _db.MenuItems.Add(new MenuItem { CafeId = cafeId, Name = name, Price = price });
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ReplyToReview(int reviewId, string reply)
    {
        if (!IsOwner) return RedirectToAction("Login", "Account");
        var ownerId = HttpContext.Session.GetInt32("UserId");
        var review = await _db.Reviews.Include(x => x.Cafe)
            .FirstOrDefaultAsync(x => x.Id == reviewId && x.Cafe!.OwnerId == ownerId);
        if (review == null) return NotFound();
        review.Reply = reply?.Trim();
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
