using BBB.Data;
using BBB.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration.UserSecrets;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.Features;

namespace BBB.Services
{
    public class AuthMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IServiceProvider _serviceProvider;

        public AuthMiddleware(RequestDelegate next, IServiceProvider serviceProvider)
        {
            _next = next;
            _serviceProvider = serviceProvider;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Get endpoint
            var endpoint = context.GetEndpoint();

            // Check whether session is available for this request
            var sessionFeature = context.Features.Get<ISessionFeature>();
            bool hasSession = sessionFeature != null;

            // Check if endpoint requires authorization
            if (true /*endpoint?.Metadata.GetMetadata<IAuthorizeData>() != null*/)
            {
                // Check if user exists in the database, if not, invalidate auth cookie
                var userIdClaim = context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(userIdClaim, out var userId))
                {
                    using var scope = _serviceProvider.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    var userExists = await db.Users.AnyAsync(u => u.Id == userId);

                    if (!userExists)
                    {
                        await context.SignOutAsync();
                    }
                }

                // Check for "Remember Me" cookie
                if (context.User?.Identity?.IsAuthenticated != true && context.Request.Cookies.TryGetValue("BBBRememberMe", out var rememberToken))
                {
                    using var scope = _serviceProvider.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    var usersWithToken = await db.Users
                        .Include(u => u.Auth)
                        .Include(u => u.Role)
                        .Where(u => u.Auth.Token != null)
                        .ToListAsync();

                    var user = usersWithToken.SingleOrDefault(x => AuthHelper.VerifyHash(rememberToken, x.Auth.Token));

                    if (user != null)
                    {
                        user.LastLogin = DateTime.UtcNow;
                        await db.SaveChangesAsync();
                        AuthHelper.CreateAuthCookie(user, context);

                        if (hasSession)
                        {
                            context.Session.SetString("UserId", user.Id.ToString());
                            context.Session.SetString("Username", user.Username);
                        }
                    }
                }
                else if (context.User?.Identity?.IsAuthenticated == true)
                {
                    // Safely read session value only if session is available
                    string? sessionUserId = null;
                    if (hasSession)
                    {
                        sessionUserId = context.Session.GetString("UserId");
                      }

                    var claimUserId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                    if (claimUserId != sessionUserId)
                    {
                        var userIdtemp = claimUserId;
                        using var scope = _serviceProvider.CreateScope();
                        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                        if (int.TryParse(userIdtemp, out var userIdout))
                        {
                            var userTemp = db.Users.Include(u => u.Auth).Include(u => u.Role).FirstOrDefault(u => u.Id == userIdout);
                            if (userTemp != null && hasSession)
                            {
                                context.Session.Clear();
                                context.Session.SetString("UserId", userTemp.Id.ToString());
                                context.Session.SetString("Username", userTemp.Username);
                            }
                        }
                    }
                }
            }

            await _next(context);
        }
    }
}
