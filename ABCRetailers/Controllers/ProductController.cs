using ABCRetailers.Models;
using ABCRetailers.Services;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetailers.Controllers
{
    public class ProductController : Controller
    {
        private readonly IAzureStorageService _storage;

        public ProductController(IAzureStorageService storage)
        {
            _storage = storage;
        }

        public async Task<IActionResult> Index()
        {
            var products = await _storage.GetAllEntitiesAsync<Product>();
            ViewBag.Message = TempData["Message"];
            return View(products);
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product, IFormFile image)
        {
            if (ModelState.IsValid)
            {
                if (image != null)
                {
                    product.ImageURL = await _storage.UploadImageAsync(image, "product-images");
                }
                await _storage.AddEntityAsync(product);
                TempData["Message"] = "Product created successfully.";
                return RedirectToAction(nameof(Index));
            }
            return View(product);
        }

        public async Task<IActionResult> Edit(string id)
        {
            var product = await _storage.GetEntityAsync<Product>("Product", id);
            if (product == null) return NotFound();
            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Product product, IFormFile image)
        {
            if (ModelState.IsValid)
            {
                if (image != null)
                {
                    product.ImageURL = await _storage.UploadImageAsync(image, "product-images");
                }
                await _storage.UpdateEntityAsync(product);
                TempData["Message"] = "Product updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            return View(product);
        }

        public async Task<IActionResult> Delete(string id)
        {
            var product = await _storage.GetEntityAsync<Product>("Product", id);
            if (product == null) return NotFound();
            return View(product);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var product = await _storage.GetEntityAsync<Product>("Product", id);
            if (product == null) return NotFound();

            await _storage.DeleteEntityAsync<Product>(product.PartitionKey, product.RowKey);
            TempData["Message"] = "Product deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}