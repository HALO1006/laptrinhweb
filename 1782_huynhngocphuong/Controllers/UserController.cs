using _1782_huynhngocphuong.Models;
using _1782_huynhngocphuong.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace _1782_huynhngocphuong.Controllers
{
    public class UserController : Controller
    {
        private readonly IUserRepository _userRepo;
        private readonly IWebHostEnvironment _webHost;

        public UserController(IUserRepository userRepo, IWebHostEnvironment webHost)
        {
            _userRepo = userRepo;
            _webHost = webHost;
        }

        private bool IsAdmin() => HttpContext.Session.GetString("UserRole") == "Admin";
        private bool IsLoggedIn() => !string.IsNullOrEmpty(HttpContext.Session.GetString("UserEmail"));

        // ───── INDEX ─────
        public IActionResult Index()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var users = _userRepo.GetAll();
            return View(users);
        }

        // ───── CREATE GET ─────
        [HttpGet]
        public IActionResult Create()
        {
            if (!IsAdmin()) return RedirectToAction("AccessDenied", "Account");
            return View();
        }

        // ───── CREATE POST ─────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(User user, IFormFile? avatarFile)
        {
            if (!IsAdmin()) return RedirectToAction("AccessDenied", "Account");

            if (ModelState.IsValid)
            {
                // Mã hóa mật khẩu
                user.Password = AccountController.HashPassword(user.Password);
                user.CreatedAt = DateTime.UtcNow;

                if (avatarFile != null && avatarFile.Length > 0)
                    user.AvatarUrl = SaveAvatar(avatarFile);

                _userRepo.Add(user);
                return RedirectToAction(nameof(Index));
            }
            return View(user);
        }

        // ───── EDIT GET ─────
        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (!IsAdmin()) return RedirectToAction("AccessDenied", "Account");

            var user = _userRepo.GetById(id);
            if (user == null) return NotFound();
            return View(user);
        }

        // ───── EDIT POST ─────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, User model, IFormFile? avatarFile, string? newPassword)
        {
            if (!IsAdmin()) return RedirectToAction("AccessDenied", "Account");

            if (id != model.Id) return NotFound();

            // Bỏ validate Password vì không bắt buộc nhập lại
            ModelState.Remove("Password");

            if (ModelState.IsValid)
            {
                var existing = _userRepo.GetById(id);
                existing.Name = model.Name;
                existing.Email = model.Email;
                existing.Role = model.Role;
                existing.DateOfBirth = model.DateOfBirth;
                existing.Address = model.Address;
                existing.PhoneNumber = model.PhoneNumber;

                // Đổi mật khẩu nếu nhập mới
                if (!string.IsNullOrWhiteSpace(newPassword))
                    existing.Password = AccountController.HashPassword(newPassword);

                // Cập nhật avatar chính
                if (avatarFile != null && avatarFile.Length > 0)
                    existing.AvatarUrl = SaveAvatar(avatarFile);

                _userRepo.Update(existing);
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        // ───── DELETE GET ─────
        [HttpGet]
        public IActionResult Delete(int id)
        {
            if (!IsAdmin()) return RedirectToAction("AccessDenied", "Account");

            var user = _userRepo.GetById(id);
            if (user == null) return NotFound();
            return View(user);
        }

        // ───── DELETE POST ─────
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            if (!IsAdmin()) return RedirectToAction("AccessDenied", "Account");

            _userRepo.Delete(id);
            return RedirectToAction(nameof(Index));
        }

        // ───── KHÓA / MỞ TÀI KHOẢN (chỉ Admin) ─────
        [HttpPost]
        public IActionResult ToggleLock(int id)
        {
            if (!IsAdmin()) return RedirectToAction("AccessDenied", "Account");

            var user = _userRepo.GetById(id);
            if (user == null) return NotFound();

            // Đảo trạng thái khóa
            user.IsLocked = !user.IsLocked;
            // Nếu khóa vĩnh viễn (bởi admin) → LockoutEnd = null để phân biệt với khóa 30p
            if (user.IsLocked)
                user.LockoutEnd = null;

            _userRepo.Update(user);
            return RedirectToAction(nameof(Index));
        }

        // ───── THÊM NHIỀU AVATAR (chỉ Admin) ─────
        [HttpGet]
        public IActionResult Avatars(int id)
        {
            if (!IsAdmin()) return RedirectToAction("AccessDenied", "Account");

            var user = _userRepo.GetById(id);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Avatars(int id, List<IFormFile> avatarFiles)
        {
            if (!IsAdmin()) return RedirectToAction("AccessDenied", "Account");

            var user = _userRepo.GetById(id);
            if (user == null) return NotFound();

            if (avatarFiles != null && avatarFiles.Count > 0)
            {
                user.Avatars ??= new List<UserAvatar>();
                foreach (var file in avatarFiles.Where(f => f.Length > 0))
                {
                    var url = SaveAvatar(file);
                    user.Avatars.Add(new UserAvatar { Url = url, UserId = user.Id });
                }
                _userRepo.Update(user);
            }

            TempData["Success"] = "Đã thêm ảnh avatar thành công!";
            return RedirectToAction(nameof(Avatars), new { id });
        }

        // ───── Helper: lưu file avatar ─────
        private string SaveAvatar(IFormFile file)
        {
            var folder = Path.Combine(_webHost.WebRootPath, "images", "avatars");
            Directory.CreateDirectory(folder);
            var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
            var path = Path.Combine(folder, fileName);
            using var stream = new FileStream(path, FileMode.Create);
            file.CopyTo(stream);
            return "/images/avatars/" + fileName;
        }
    }
}
