using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NearCafeFinder.Models;

namespace NearCafeFinder.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _db;
    public AccountController(AppDbContext db) => _db = db;
    [HttpGet] public IActionResult Login() => View();

    [HttpPost]
    public async Task<IActionResult> Login(string email, string password)
    {
        var user = await _db.Users.FirstOrDefaultAsync(x => x.Email == email.Trim().ToLower());
        if (user == null || !AppDbContext.VerifyPassword(password, user.PasswordHash))
        { ViewBag.Error = "Wrong email or password."; return View(); }
        SetSession(user);
        return user.Role switch
        {
            UserRole.Admin => RedirectToAction("Index", "Admin"),
            UserRole.Owner => RedirectToAction("Index", "Owner"),
            _ => RedirectToAction("Index", "Home")
        };
    }

    [HttpGet] public IActionResult Register() => View();
    [HttpPost]
    public async Task<IActionResult> Register(string name, string email, string password, UserRole role)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || password.Length < 6)
        { ViewBag.Error = "Enter a name, valid email and password of at least 6 characters."; return View(); }
        if (role == UserRole.Admin) role = UserRole.User;
        email = email.Trim().ToLower();
        if (await _db.Users.AnyAsync(x => x.Email == email))
        { ViewBag.Error = "This email is already registered."; return View(); }
        var user = new AppUser { Name = name.Trim(), Email = email, PasswordHash = AppDbContext.HashPassword(password), Role = role };
        _db.Users.Add(user); await _db.SaveChangesAsync();
        SetSession(user);
        return role == UserRole.Owner ? RedirectToAction("Index", "Owner") : RedirectToAction("Index", "Home");
    }
    public IActionResult Logout() { HttpContext.Session.Clear(); return RedirectToAction("Index", "Home"); }

    [HttpGet]
    public IActionResult ForgotPassword() => View();

    [HttpPost]
    public async Task<IActionResult> ForgotPassword(string email, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
        {
            ViewBag.Error = "Enter your email and a new password of at least 6 characters.";
            return View();
        }
        var user = await _db.Users.FirstOrDefaultAsync(x => x.Email == email.Trim().ToLower());
        if (user == null)
        {
            ViewBag.Error = "No account uses that email.";
            return View();
        }
        user.PasswordHash = AppDbContext.HashPassword(newPassword);
        await _db.SaveChangesAsync();
        ViewBag.Success = "Password updated. You can now log in.";
        return View();
    }
    private void SetSession(AppUser user)
    {
        HttpContext.Session.SetInt32("UserId", user.Id);
        HttpContext.Session.SetString("UserName", user.Name);
        HttpContext.Session.SetString("UserRole", user.Role.ToString());
    }
}
