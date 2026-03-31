using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebsiteBanHang.Models;
using WebsiteBanHang.Repositories;
using Microsoft.AspNetCore.Authorization;

namespace WebsiteBanHang.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")] // Recommended for admin area
    public class ProductController : Controller
    {
        private readonly IProductRepository _productRepository;
        private readonly ICategoryRepository _categoryRepository;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly ApplicationDbContext _context;

        public ProductController(IProductRepository productRepository,
            ICategoryRepository categoryRepository,
            IWebHostEnvironment webHostEnvironment,
            ApplicationDbContext context)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
            _webHostEnvironment = webHostEnvironment;
            _context = context;
        }

        // GET: /Product
        public async Task<IActionResult> Index()
        {
            var products = await _productRepository.GetAllAsync();
            return View(products);
        }

        // GET: /Product/Create
        public async Task<IActionResult> Create()
        {
            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name");
            return View();
        }

        // POST: /Product/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product, IFormFile? imageFile, List<IFormFile>? subImages)
        {
            if (ModelState.IsValid)
            {
                if (imageFile != null && imageFile.Length > 0)
                {
                    product.ImageUrl = await SaveImageAsync(imageFile);
                }

                await _productRepository.AddAsync(product);

                // Handle Sub Images
                if (subImages != null && subImages.Count > 0)
                {
                    foreach (var file in subImages)
                    {
                        if (file.Length > 0)
                        {
                            var url = await SaveImageAsync(file);
                            _context.ProductImages.Add(new ProductImage { Url = url, ProductId = product.Id });
                        }
                    }
                    await _context.SaveChangesAsync();
                }

                return RedirectToAction(nameof(Index));
            }
            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // GET: /Product/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null) return NotFound();

            // Load extra images
            product.Images = _context.ProductImages.Where(pi => pi.ProductId == id).ToList();

            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // POST: /Product/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product product, IFormFile? imageFile, bool removeImage = false, List<IFormFile>? subImages = null, List<int>? deleteSubImages = null)
        {
            if (id != product.Id) return NotFound();

            if (ModelState.IsValid)
            {
                if (removeImage)
                {
                    // Xóa ảnh cũ khỏi ổ đĩa
                    if (!string.IsNullOrEmpty(product.ImageUrl))
                        DeleteImage(product.ImageUrl);
                    product.ImageUrl = null;
                }
                else if (imageFile != null && imageFile.Length > 0)
                {
                    // Thay ảnh mới
                    if (!string.IsNullOrEmpty(product.ImageUrl))
                        DeleteImage(product.ImageUrl);
                    product.ImageUrl = await SaveImageAsync(imageFile);
                }

                await _productRepository.UpdateAsync(product);

                // Handle Sub Images Add
                if (subImages != null && subImages.Count > 0)
                {
                    foreach (var file in subImages)
                    {
                        if (file.Length > 0)
                        {
                            var url = await SaveImageAsync(file);
                            _context.ProductImages.Add(new ProductImage { Url = url, ProductId = product.Id });
                        }
                    }
                }

                // Handle Sub Images Delete
                if (deleteSubImages != null && deleteSubImages.Count > 0)
                {
                    foreach(var imgId in deleteSubImages)
                    {
                        var pi = await _context.ProductImages.FindAsync(imgId);
                        if(pi != null)
                        {
                            DeleteImage(pi.Url);
                            _context.ProductImages.Remove(pi);
                        }
                    }
                }

                if ((subImages != null && subImages.Count > 0) || (deleteSubImages != null && deleteSubImages.Count > 0))
                {
                    await _context.SaveChangesAsync();
                }

                return RedirectToAction(nameof(Index));
            }
            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // GET: /Product/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null) return NotFound();
            return View(product);
        }

        // GET: /Product/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null) return NotFound();
            return View(product);
        }

        // POST: /Product/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product != null && !string.IsNullOrEmpty(product.ImageUrl))
                DeleteImage(product.ImageUrl);

            await _productRepository.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }

        // ===== Helpers =====
        private async Task<string> SaveImageAsync(IFormFile imageFile)
        {
            var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "products");
            Directory.CreateDirectory(uploadsFolder);

            var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(imageFile.FileName)}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            await imageFile.CopyToAsync(stream);

            return $"/images/products/{uniqueFileName}";
        }

        private void DeleteImage(string imageUrl)
        {
            var filePath = Path.Combine(_webHostEnvironment.WebRootPath,
                imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);
        }
    }
}
