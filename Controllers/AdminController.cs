using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NearCafeFinder.Models;

namespace NearCafeFinder.Controllers;

public class AdminController : Controller
{
    private readonly AppDbContext _db;
    public AdminController(AppDbContext db) => _db = db;
    private bool IsAdmin => HttpContext.Session.GetString("UserRole") == nameof(UserRole.Admin);

    public async Task<IActionResult> Index()
    {
        if (!IsAdmin) return RedirectToAction("Login", "Account");
        ViewBag.UserCount = await _db.Users.CountAsync();
        ViewBag.CafeCount = await _db.Cafes.CountAsync();
        ViewBag.ReviewCount = await _db.Reviews.CountAsync();
        return View(await _db.Cafes.Include(x => x.Owner).OrderBy(x => x.Status).ToListAsync());
    }
    [HttpPost]
    public async Task<IActionResult> SetStatus(int id, CafeStatus status)
    {
        if (!IsAdmin) return RedirectToAction("Login", "Account");
        var cafe = await _db.Cafes.FindAsync(id);
        if (cafe == null) return NotFound();
        cafe.Status = status; await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
    [HttpPost]
    public async Task<IActionResult> RemoveReview(int id)
    {
        if (!IsAdmin) return RedirectToAction("Login", "Account");
        var review = await _db.Reviews.FindAsync(id);
        if (review != null) { _db.Reviews.Remove(review); await _db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Index));
    }
}
