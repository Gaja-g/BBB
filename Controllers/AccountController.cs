using BBB.Data;
using BBB.Models;
using BBB.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

public class AccountController : Controller
{
    private readonly AppDbContext _db;

    public AccountController(AppDbContext context)
    {
        _db = context;
    }

    public IActionResult Index()
    {
        var userIdStr = HttpContext.Session.GetString("UserId");
        int userId;

        if (!int.TryParse(userIdStr, out userId))
            return StatusCode(418, "I'm a teapot");

        var vm = GetEditAccountModel(userId);
        if (vm == null)
        {
            return RedirectToAction("Login", "Account");
        }

        return View("Account", vm);
    }

    // POST: /Home/Account
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public IActionResult Account(EditAccountModel model)
    {
        var userIdStr = HttpContext.Session.GetString("UserId");
        Debug.WriteLine($"{model.BorrowedCount} XD");
        int userId;

        if (!int.TryParse(userIdStr, out userId))
            return StatusCode(418, "I'm a teapot");

        var user = _db.Users.Include(u => u.Auth).FirstOrDefault(u => u.Id == userId);

        if (user == null)
            return RedirectToAction("Login", "Account");

        // update username + email
        user.Username = model.Username.Trim();
        string? error = null;
        string? message = null;
        // handle password change
        if (!string.IsNullOrWhiteSpace(model.NewPassword) ||
            !string.IsNullOrWhiteSpace(model.ConfirmPassword))
        {
            if (string.IsNullOrWhiteSpace(model.NewPassword) ||
                string.IsNullOrWhiteSpace(model.ConfirmPassword))
            {
                error = "Password fields cannot be empty.";
            }
            else if (model.NewPassword != model.ConfirmPassword)
            {
                error = "Passwords do not match.";
            }
            else if (model.NewPassword.Length < 8 || !model.NewPassword.Any(char.IsDigit))
            {
                error = "Password must be at least 8 characters long and contain at least one number.";
            }
            else
            {
                // update hashed password + salt
                byte[] salt = RandomNumberGenerator.GetBytes(16);
                string saltBase64 = Convert.ToBase64String(salt);

                byte[] hash = PBKDF2Hasher.Hash(model.NewPassword, salt);
                string hashBase64 = Convert.ToBase64String(hash);

                user.Auth.PasswordHash = hashBase64;
                user.Auth.Token = saltBase64;
            }
        }

        if (error == null)
        {
            _db.SaveChanges();
            message = "Your information has been updated successfully.";
            HttpContext.Session.SetString("Username", user.Username);
        }
        var vm = GetEditAccountModel(userId);
        if (vm == null) return View("Account", vm);
        vm.Error = error;
        vm.Message = message;
        return View("Account", vm);
    }

    [HttpGet]
    public IActionResult GetGames()
    {
        var statusOrder = new[] { 1, 3, 2, 4 };

        var userId = HttpContext.Session.GetString("UserId");
        var username = HttpContext.Session.GetString("Username");

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(); // User not logged in
        }
        int userID;

        if (!int.TryParse(userId, out userID))
            return StatusCode(418, "I'm a teapot");


        var games = _db.BoardGames
            .Where(
                g => _db.BoardGameUsers.FirstOrDefault(
                    bgu => bgu.UserId == userID &&
                    (bgu.ReturnDate == null || bgu.ReturnDate > DateTime.Now) &&
                    g.Id == bgu.BoardGameId
                ) != null
            )
            .Select(g => new
            {
                g.Id,
                g.Title,
                g.Description,
                g.Image,
                Tags = g.BoardGameTags.Select(bt => new
                {
                    Id = bt.Tag.Id,
                    Name = bt.Tag.Name,
                    TagGroupId = bt.Tag.TagGroupId,
                    TagGroupName = bt.Tag.TagGroup.Name,
                }),
                g.StatusId,
                StatusName = g.Status.Name
            })
            .ToList()
            .OrderBy(g => g.Title)
            .GroupBy(g => g.StatusId)
            .OrderBy(g => Array.IndexOf(statusOrder, g.Key))
            .SelectMany(g => g)
            .ToList();

        return Json(games);
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    public IActionResult Login(string username, string password, bool rememberMe = true)
    {
        // Check if already logged in
        if (HttpContext.User?.Identity?.IsAuthenticated == true)
        {
            var userIdClaim = HttpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out var userId))
            {
                var userTemp = _db.Users.Include(u => u.Auth).Include(u => u.Role).FirstOrDefault(u => u.Id == userId);
                if (userTemp != null)
                {
                    HttpContext.Session.SetString("UserId", userTemp.Id.ToString());
                    HttpContext.Session.SetString("Username", userTemp.Username);
                    return RedirectToAction("Index", "Home");
                }
            }
        }

        // If not logged in check for remember me cookie and log in
        if (Request.Cookies.TryGetValue("BBBRememberMe", out var rememberToken))
        {
            var usersWithToken = _db.Users
                .Include(u => u.Auth)
                .Include(u => u.Role)
                .Where(u => u.Auth.Token != null)
                .ToList();

            var userTemp = usersWithToken.FirstOrDefault(u => AuthHelper.VerifyHash(rememberToken, u.Auth.Token));

            if (userTemp != null)
            {
                // Automatically log in
                AuthHelper.CreateAuthCookie(userTemp, HttpContext);

                // Update last login
                userTemp.LastLogin = DateTime.UtcNow;
                _db.SaveChangesAsync();

                HttpContext.Session.SetString("UserId", userTemp.Id.ToString());
                HttpContext.Session.SetString("Username", userTemp.Username);
                return RedirectToAction("Index", "Home");
            }
        }

        User? user = _db.Users.FirstOrDefault(u => u.Username == username);
        if (user == null)
        {
            return StatusCode(418, "I'm a teapot");
        }
        Auth? auth = _db.Auths.FirstOrDefault(a => a.UserId == user.Id);
        if (auth == null)
        {
            return StatusCode(418, "I'm a teapot");
        }

        /*
        // temp: 
        var us = _db.Users.OrderBy(x => x.Id).ToList();
        for (int i = 1; i < us.Count() +1; i++)
        {
            string pass = "";

            switch (i)
            {
                case 1:
                    pass = "guest"; 
                    break;
                case 2:
                    pass = "user";
                    break;
                case 3:
                    pass = "admin";
                    break;
                case 4:
                    pass = "luigipass";
                    break;
                case 5:
                    pass = "mariopass";
                    break;
                case 6:
                    pass = "2";
                    break;
                default:
                    break;
            }

            us[i-1].Auth.PasswordHash = AuthHelper.CreateHash(pass);
            Debug.WriteLine("For user: " + us[i-1].Username + " We set password of: " + pass);
        }
        _db.SaveChanges();
        */

        if (!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password))
        {
            if (AuthHelper.VerifyHash(password, auth.PasswordHash))
            {
                if (rememberMe)
                {
                    AuthHelper.CreateRememberMeCookie(user, HttpContext, _db);
                }

                AuthHelper.CreateAuthCookie(user, HttpContext);
                HttpContext.Session.SetString("UserId", user.Id.ToString());
                HttpContext.Session.SetString("Username", user.Username);
                return RedirectToAction("Index", "Home");
            }
        }

        return StatusCode(418, "I'm a teapot");
    }

    [HttpGet]
    [Authorize]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();

        // Remove remember me cookie if exists
        if (Request.Cookies.ContainsKey("BBBRememberMe"))
        {
            Response.Cookies.Delete("BBBRememberMe");
        }

        HttpContext.SignOutAsync("BBBAuth");
        return RedirectToAction("Index", "Home");
    }

    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [Authorize(Roles = "admin")]
    public ActionResult AddUser(string userName, string userEmail, string userPassword)
    {
        var pattern = @"^[A-Za-z0-9._%+-]+@student\.sdu\.dk$";
        bool isMatch = Regex.IsMatch(userEmail, pattern, RegexOptions.IgnoreCase);

        if (!string.IsNullOrWhiteSpace(userName) && !string.IsNullOrWhiteSpace(userEmail) && !string.IsNullOrWhiteSpace(userPassword) && isMatch)
        {

            byte[] salt = RandomNumberGenerator.GetBytes(16);
            string saltBase64 = Convert.ToBase64String(salt);

            byte[] hash = PBKDF2Hasher.Hash(userPassword, salt);
            string hashBase64 = Convert.ToBase64String(hash);

            var user = new User { Username = userName, Email = userEmail, Auth = new Auth { PasswordHash = hashBase64, Token = saltBase64 }, RoleId = 2 };
            _db.Users.Add(user);
            _db.SaveChanges();
        }

        return RedirectToAction("Login", "Account");
    }

    public class Credentials
    {
        public required string userName { get; set; }
        public required string userEmail { get; set; }
    }

    [HttpPost]
    public JsonResult CheckUserAvailability([FromBody] Credentials creds)
    {
        bool usernameTaken = _db.Users.Any(u => u.Username == creds.userName);
        bool emailTaken = _db.Users.Any(u => u.Email == creds.userEmail);

        return Json(new
        {
            usernameTaken,
            emailTaken
        });
    }

    private EditAccountModel? GetEditAccountModel(int userId)
    {
        var user = _db.Users.FirstOrDefault(u => u.Id == userId);
        if (user == null)
            return null;
        var borrowedCount = _db.BoardGameUsers
            .Count(x => x.UserId == userId && x.ReturnDate == null);

        var vm = new EditAccountModel
        {
            Username = user.Username,
            Email = user.Email,
            BorrowedCount = borrowedCount
        };
        return vm;
    }
}