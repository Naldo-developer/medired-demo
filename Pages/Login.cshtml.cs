using System.Security.Claims;
using MediRed.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace MediRed.Pages;
public class LoginModel(AppDbContext db, PasswordHasher<AppUser> hasher) : PageModel
{
    public string? ErrorMessage { get; set; }
    public IActionResult OnGet() => User.Identity?.IsAuthenticated == true ? RedirectToPage("/Index") : Page();

    public async Task<IActionResult> OnPostDemoAsync(string account)
    {
        // These intentional demo shortcuts are available only on the local computer.
        if (HttpContext.Connection.RemoteIpAddress is not { } ip || !System.Net.IPAddress.IsLoopback(ip)) return Forbid();
        var email = account switch { "lucia" => "lucia@medired.demo", "camila" => "camila@medired.demo", _ => "" };
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == email);
        if (user is null) return BadRequest();
        return await SignInAsync(user);
    }

    public async Task<IActionResult> OnPostPasswordAsync(string? email, string? password)
    {
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == (email ?? "").Trim().ToLower());
        if (user is null || string.IsNullOrEmpty(password) || hasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            ErrorMessage = "El correo o la contraseña no son correctos.";
            return Page();
        }
        return await SignInAsync(user);
    }

    private async Task<IActionResult> SignInAsync(AppUser user)
    {
        var identity = new ClaimsIdentity(new[] {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Role, user.Role), new Claim("Initials", user.Initials), new Claim("Specialty", user.Specialty)
        }, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = true });
        return RedirectToPage(user.Role == "Doctor" ? "/Doctor/Compartidos" : "/Paciente/Historial");
    }
}
