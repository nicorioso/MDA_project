using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Mda.Panel.Pages;

public sealed class LoginModel(IConfiguration configuration) : PageModel
{
    public async Task<IActionResult> OnPostAsync(string? username, string? password)
    {
        var expectedUser = configuration["Editor:Username"];
        var expectedPassword = configuration["Editor:Password"];
        if (string.IsNullOrWhiteSpace(expectedUser) || string.IsNullOrWhiteSpace(expectedPassword))
            return StatusCode(StatusCodes.Status503ServiceUnavailable);

        var submitted = SHA256.HashData(Encoding.UTF8.GetBytes(password ?? ""));
        var expected = SHA256.HashData(Encoding.UTF8.GetBytes(expectedPassword));
        if (!CryptographicOperations.FixedTimeEquals(submitted, expected) || username != expectedUser)
        {
            ModelState.AddModelError("", "Credenciales incorrectas.");
            return Page();
        }

        var identity = new ClaimsIdentity(
            [new(ClaimTypes.Name, expectedUser), new(ClaimTypes.Role, "Editor")],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
        return RedirectToPage("/Index");
    }
}
