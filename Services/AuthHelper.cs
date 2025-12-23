using BBB.Data;
using BBB.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;

namespace BBB.Services
{
    public static class AuthHelper
    {
        public static async void CreateAuthCookie(User user, HttpContext httpContext)
        {
            // Set Cookie data
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Role, (user.Role.Name).ToString())
            };

            // Set identity and principal
            var identity = new ClaimsIdentity(claims, "BBBAuth");
            var principal = new ClaimsPrincipal(identity);

            // Set auth cookie
            await httpContext.SignInAsync("BBBAuth", principal);
        }

        public static bool VerifyHash(string rawToken, string tokenHash)
        {
            if (string.IsNullOrEmpty(rawToken) || string.IsNullOrEmpty(tokenHash))
                return false;

            // BCrypt hashes start with $2a$, $2b$, $2y$, etc.
            if (!tokenHash.StartsWith("$2"))
                return false;

            try
            {
                return BCrypt.Net.BCrypt.Verify(rawToken, tokenHash);
            }
            catch
            {
                return false;
            }
        }

        // Unified hash creation used for passwords and tokens
        public static string CreateHash(string input)
        {
            if (string.IsNullOrEmpty(input))
                throw new ArgumentException("Input cannot be null or empty", nameof(input));

            return BCrypt.Net.BCrypt.HashPassword(input);
        }

        public static async void CreateRememberMeCookie(User user, HttpContext httpContext, AppDbContext db)
        {
            // Generate raw token
            var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            var tokenHash = CreateHash(rawToken);

            // Find supplied user
            var handle = await db.Users
                                 .Include(u => u.Auth)
                                 .FirstOrDefaultAsync(u => u.Id == user.Id);

            // If user was found store token in Auth table
            if (handle != null)
            {
                handle.Auth.Token = tokenHash;
                await db.SaveChangesAsync();
            }
            else
            {
                throw new Exception("User not found in db for RememberMe token creation.");
            }

            // Set RememberMe cookie
            httpContext.Response.Cookies.Append("BBBRememberMe", rawToken, new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Strict,
                Secure = true,
                Expires = DateTimeOffset.UtcNow.AddDays(30)
            });
        }
    }
}
