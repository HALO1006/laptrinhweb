using _1782_huynhngocphuong.Models;
using _1782_huynhngocphuong.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace _1782_huynhngocphuong.Controllers
{
    [Authorize]
    public class CategoryController : Controller
    {
        private readonly ICategoryRepository _repo;
        private readonly IWebHostEnvironment _webHost;

        public CategoryController(ICategoryRepository repo, IWebHostEnvironment webHost)
        {
            _repo = repo;
            _webHost = webHost;
        }

        private async Task<string> SaveImage(IFormFile file)
        {
            var folder = Path.Combine(_webHost.WebRootPath, "images", "categories");
            Directory.CreateDirectory(folder);
            var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
            using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
            await file.CopyToAsync(stream);
            return "/images/categories/" + fileName;
        }

        // ───── INDEX – User & Admin đều xem được ─────
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var cats = await _repo.GetAllAsync();
            return View(cats);
        }

        // ───── CREATE – Chỉ Admin ─────
        [HttpGet]
        [Authorize(Roles = SD.Role_Admin)]
        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Create(Category category, IFormFile? imageFile)
        {
            if (ModelState.IsValid)
            {
                if (imageFile != null && imageFile.Length > 0)
                    category.ImageUrl = await SaveImage(imageFile);
                await _repo.AddAsync(category);
                return RedirectToAction(nameof(Index));
            }
            return View(category);
        }

        // ───── EDIT – Chỉ Admin ─────
        [HttpGet]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Edit(int id)
        {
            var cat = await _repo.GetByIdAsync(id);
            if (cat == null) return NotFound();
            return View(cat);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Edit(int id, Category category, IFormFile? imageFile)
        {
            if (id != category.Id) return NotFound();
            if (ModelState.IsValid)
            {
                var existing = await _repo.GetByIdAsync(id);
                existing.Name = category.Name;
                if (imageFile != null && imageFile.Length > 0)
                    existing.ImageUrl = await SaveImage(imageFile);
                await _repo.UpdateAsync(existing);
                return RedirectToAction(nameof(Index));
            }
            return View(category);
        }

        // ───── DELETE – Chỉ Admin ─────
        [HttpGet]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Delete(int id)
        {
            var cat = await _repo.GetByIdAsync(id);
            if (cat == null) return NotFound();
            return View(cat);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _repo.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}
