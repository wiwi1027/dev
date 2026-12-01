using System.Security.Claims;
using CampRegistration.Data;
using CampRegistration.Models;
using CampRegistration.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace CampRegistration.Controllers;
public class AccountController(CampDbContext db, IPasswordHasher<AppUser> hasher) : Controller
{
    [HttpGet] public IActionResult Login(string? returnUrl = null) => View(new LoginInput { ReturnUrl = returnUrl });
    [HttpPost] public async Task<IActionResult> Login(LoginInput input)
    {
        if (!ModelState.IsValid) return View(input);
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == input.Email.Trim().ToLowerInvariant() && x.IsActive);
        if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, input.Password) == PasswordVerificationResult.Failed)
        { ModelState.AddModelError("", "電子郵件或密碼錯誤。"); return View(input); }
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()), new Claim(ClaimTypes.Name, user.Name), new Claim(ClaimTypes.Role, user.Role) }, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        if (Url.IsLocalUrl(input.ReturnUrl)) return LocalRedirect(input.ReturnUrl!);
        return user.Role == "Admin" ? RedirectToAction("Index", "AdminCamps") : RedirectToAction("Index", "Camps");
    }
    [Authorize, HttpPost] public async Task<IActionResult> Logout()
    { await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme); return RedirectToAction("Index", "Camps"); }
    public IActionResult Denied() { Response.StatusCode = 403; return View(); }
}
