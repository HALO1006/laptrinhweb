using _1782_huynhngocphuong.Models;
using _1782_huynhngocphuong.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;

namespace _1782_huynhngocphuong.Controllers
{
    public class AccountController : Controller
    {
        private readonly IUserRepository _userRepo;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public AccountController(IUserRepository userRepo,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager)
        {
            _userRepo = userRepo;
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
        }

        public static string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes).ToLower();
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (!string.IsNullOrEmpty(HttpContext.Session.GetString("UserEmail")))
                return RedirectToAction("Index", "Home");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password)
        {
            var user = _userRepo.GetByEmail(email);

            if (user == null) { ViewBag.Error = "Email không tồn tại."; return View(); }

            if (user.IsLocked && user.LockoutEnd == null)
            { ViewBag.Error = "Tài khoản của bạn đã bị khóa bởi Admin."; return View(); }

            if (user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTime.UtcNow)
            {
                var remaining = (int)(user.LockoutEnd.Value - DateTime.UtcNow).TotalMinutes + 1;
                ViewBag.Error = $"Tài khoản tạm khóa. Thử lại sau {remaining} phút.";
                return View();
            }

            if (user.LockoutEnd.HasValue && user.LockoutEnd.Value <= DateTime.UtcNow)
            {
                user.LockoutEnd = null;
                user.FailedLoginAttempts = 0;
                _userRepo.Update(user);
            }

            var hashed = HashPassword(password);
            if (user.Password != hashed)
            {
                user.FailedLoginAttempts++;
                if (user.FailedLoginAttempts >= 5)
                {
                    user.LockoutEnd = DateTime.UtcNow.AddMinutes(30);
                    user.FailedLoginAttempts = 0;
                    _userRepo.Update(user);
                    ViewBag.Error = "Nhập sai 5 lần. Tài khoản bị khóa 30 phút.";
                }
                else
                {
                    _userRepo.Update(user);
                    ViewBag.Error = $"Mật khẩu không đúng. Còn {5 - user.FailedLoginAttempts} lần.";
                }
                return View();
            }

            // Reset counter
            user.FailedLoginAttempts = 0;
            user.LockoutEnd = null;
            _userRepo.Update(user);

            // ─── Session (giữ cho các view hiện có) ───
            HttpContext.Session.SetString("UserEmail", user.Email);
            HttpContext.Session.SetString("UserName", user.Name);
            HttpContext.Session.SetString("UserRole", user.Role);
            HttpContext.Session.SetInt32("UserId", user.Id);

            // ─── Identity sign-in (cho [Authorize(Roles)]) ───
            await EnsureIdentityUserAsync(user);
            var appUser = await _userManager.FindByEmailAsync(user.Email);
            if (appUser != null)
                await _signInManager.SignInAsync(appUser, isPersistent: false);

            return RedirectToAction("Index", "Home");
        }

        // Đồng bộ user từ bảng Users → Identity AspNetUsers
        private async Task EnsureIdentityUserAsync(User user)
        {
            // Tạo roles nếu chưa có
            foreach (var role in new[] { SD.Role_Admin, SD.Role_Customer, SD.Role_Employee, SD.Role_Company })
                if (!await _roleManager.RoleExistsAsync(role))
                    await _roleManager.CreateAsync(new IdentityRole(role));

            var appUser = await _userManager.FindByEmailAsync(user.Email);
            if (appUser == null)
            {
                appUser = new ApplicationUser
                {
                    UserName = user.Email,
                    Email = user.Email,
                    FullName = user.Name,
                    Address = user.Address,
                    EmailConfirmed = true
                };
                await _userManager.CreateAsync(appUser, "Temp@123456");
            }

            // Đồng bộ role
            var identityRole = user.Role == "Admin" ? SD.Role_Admin : SD.Role_Customer;
            var currentRoles = await _userManager.GetRolesAsync(appUser);
            if (!currentRoles.Contains(identityRole))
            {
                if (currentRoles.Any())
                    await _userManager.RemoveFromRolesAsync(appUser, currentRoles);
                await _userManager.AddToRoleAsync(appUser, identityRole);
            }
        }

        [HttpGet]
        public IActionResult Register() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(string name, string email, string password, string confirmPassword, DateTime dateOfBirth)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Vui lòng điền đầy đủ thông tin.";
                return View();
            }

            if (password != confirmPassword)
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp.";
                return View();
            }

            if (_userRepo.GetByEmail(email) != null)
            {
                ViewBag.Error = "Email này đã được sử dụng.";
                return View();
            }

            var user = new User
            {
                Name = name,
                Email = email,
                Password = HashPassword(password),
                Role = "User",
                DateOfBirth = dateOfBirth,
                CreatedAt = DateTime.UtcNow
            };

            _userRepo.Add(user);

            // Đồng bộ Identity
            await EnsureIdentityUserAsync(user);

            ViewBag.Success = "Đăng ký thành công! Vui lòng đăng nhập.";
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
