using _1782_huynhngocphuong.Models;
using _1782_huynhngocphuong.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace _1782_huynhngocphuong.Controllers
{
    [Authorize]
    public class ProductController : Controller
    {
        private readonly IProductRepository _productRepo;
        private readonly ICategoryRepository _categoryRepo;
        private readonly IWebHostEnvironment _webHost;

        public ProductController(IProductRepository productRepo,
                                 ICategoryRepository categoryRepo,
                                 IWebHostEnvironment webHost)
        {
            _productRepo = productRepo;
            _categoryRepo = categoryRepo;
            _webHost = webHost;
        }

        // ───── INDEX – User & Admin đều xem được ─────
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var products = await _productRepo.GetAllAsync();
            return View(products);
        }

        // ───── DETAILS – User & Admin đều xem được ─────
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            var product = await _productRepo.GetByIdAsync(id);
            if (product == null) return NotFound();
            return View(product);
        }

        // ───── CREATE – Chỉ Admin ─────
        [HttpGet]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Create()
        {
            var categories = await _categoryRepo.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Create(Product product,
                                                IFormFile? imageFile,
                                                List<IFormFile>? additionalImages)
        {
            if (ModelState.IsValid)
            {
                if (imageFile != null && imageFile.Length > 0)
                    product.ImageUrl = await SaveImage(imageFile);

                await _productRepo.AddAsync(product);

                if (additionalImages != null && additionalImages.Count > 0)
                {
                    product.Images ??= new List<ProductImage>();
                    foreach (var img in additionalImages.Where(f => f.Length > 0))
                    {
                        var url = await SaveImage(img);
                        product.Images.Add(new ProductImage { Url = url, ProductId = product.Id });
                    }
                    await _productRepo.UpdateAsync(product);
                }

                return RedirectToAction(nameof(Index));
            }

            var categories = await _categoryRepo.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name");
            return View(product);
        }

        // ───── EDIT – Chỉ Admin ─────
        [HttpGet]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _productRepo.GetByIdAsync(id);
            if (product == null) return NotFound();

            var categories = await _categoryRepo.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Edit(int id, Product product, IFormFile? imageFile)
        {
            if (id != product.Id) return NotFound();

            if (ModelState.IsValid)
            {
                var existing = await _productRepo.GetByIdAsync(id);
                existing.Name = product.Name;
                existing.Price = product.Price;
                existing.Description = product.Description;
                existing.CategoryId = product.CategoryId;

                if (imageFile != null && imageFile.Length > 0)
                    existing.ImageUrl = await SaveImage(imageFile);

                await _productRepo.UpdateAsync(existing);
                return RedirectToAction(nameof(Index));
            }

            var categories = await _categoryRepo.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // ───── DELETE – Chỉ Admin ─────
        [HttpGet]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _productRepo.GetByIdAsync(id);
            if (product == null) return NotFound();
            return View(product);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _productRepo.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }

        private async Task<string> SaveImage(IFormFile file)
        {
            var uploadsFolder = Path.Combine(_webHost.WebRootPath, "images", "products");
            Directory.CreateDirectory(uploadsFolder);
            var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
            var filePath = Path.Combine(uploadsFolder, fileName);
            using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);
            return "/images/products/" + fileName;
        }
    }
}
