using ABCRetailers.Models;
using ABCRetailers.Models.ViewModels;
using ABCRetailers.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Text.Json;

namespace ABCRetailers.Controllers
{
    public class OrderController : Controller
    {
        private readonly IAzureStorageService _storage;
        private readonly ILogger<OrderController> _logger;

        public OrderController(IAzureStorageService storage, ILogger<OrderController> logger)
        {
            _storage = storage;
            _logger = logger;
        }

       
        public async Task<IActionResult> Index()
        {
            var orders = await _storage.GetAllEntitiesAsync<Order>();
            ViewBag.Message = TempData["Message"];
            return View(orders.OrderByDescending(o => o.OrderDate));
        }

       
        public async Task<IActionResult> Create()
        {
            var model = new OrderCreateViewModel();
            await PopulateDropdowns(model);
            return View(model);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(OrderCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdowns(model);
                return View(model);
            }

            var customer = await _storage.GetEntityAsync<Customer>("Customer", model.CustomerId);
            var product = await _storage.GetEntityAsync<Product>("Product", model.ProductId);

            if (customer == null || product == null)
                return BadRequest("Invalid customer or product selected");

            if (model.Quantity > product.StockAvailable)
            {
                ModelState.AddModelError("Quantity", "Quantity exceeds available stock.");
                await PopulateDropdowns(model);
                return View(model);
            }

            
            product.StockAvailable -= model.Quantity;
            await _storage.UpdateEntityAsync(product);

            var order = new Order
            {
                PartitionKey = "Order",
                RowKey = Guid.NewGuid().ToString(),
                OrderId = Guid.NewGuid().ToString(),
                CustomerId = customer.RowKey,
                Username = customer.Username,
                ProductId = product.RowKey,
                ProductName = product.ProductName,
                Quantity = model.Quantity,
                UnitPrice = (double)product.Price,
                TotalPrice = (double)product.Price * model.Quantity,
                OrderDate = DateTime.UtcNow,
                Status = "Submitted"
            };

            await _storage.AddEntityAsync(order);

            
            var stockUpdate = new { ProductId = product.RowKey, StockLeft = product.StockAvailable };
            await _storage.SendStockUpdateAsync(JsonSerializer.Serialize(stockUpdate));

            TempData["Message"] = "Order created successfully.";
            return RedirectToAction(nameof(Index));
        }

        
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var order = await _storage.GetEntityAsync<Order>("Order", id);
            if (order == null) return NotFound();

            var products = await _storage.GetAllEntitiesAsync<Product>();
            ViewBag.Products = products.Select(p => new SelectListItem
            {
                Value = p.RowKey,
                Text = $"{p.ProductName} (Stock: {p.StockAvailable})"
            }).ToList();

            return View(order);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, Order model)
        {
            if (id != model.RowKey) return BadRequest();
            if (!ModelState.IsValid)
            {
                var products = await _storage.GetAllEntitiesAsync<Product>();
                ViewBag.Products = products.Select(p => new SelectListItem
                {
                    Value = p.RowKey,
                    Text = $"{p.ProductName} (Stock: {p.StockAvailable})"
                }).ToList();
                return View(model);
            }

            var order = await _storage.GetEntityAsync<Order>("Order", id);
            if (order == null) return NotFound();

            var product = await _storage.GetEntityAsync<Product>("Product", model.ProductId);
            if (product == null)
            {
                ModelState.AddModelError("ProductId", "Invalid product selected");
                await PopulateDropdowns(new OrderCreateViewModel());
                return View(model);
            }

            
            var previousProduct = await _storage.GetEntityAsync<Product>("Product", order.ProductId);
            if (previousProduct != null)
            {
                previousProduct.StockAvailable += order.Quantity;
                await _storage.UpdateEntityAsync(previousProduct);
            }

            product.StockAvailable -= model.Quantity;
            await _storage.UpdateEntityAsync(product);

            order.ProductId = product.RowKey;
            order.ProductName = product.ProductName;
            order.Quantity = model.Quantity;
            order.UnitPrice = (double)product.Price;
            order.TotalPrice = (double)product.Price * model.Quantity;
            order.OrderDate = model.OrderDate;
            order.Status = model.Status;

            await _storage.UpdateEntityAsync(order);

            var stockUpdate = new { ProductId = product.RowKey, StockLeft = product.StockAvailable };
            await _storage.SendStockUpdateAsync(JsonSerializer.Serialize(stockUpdate));

            TempData["Message"] = "Order updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();
            var order = await _storage.GetEntityAsync<Order>("Order", id);
            if (order == null) return NotFound();
            return View(order);
        }

        
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var order = await _storage.GetEntityAsync<Order>("Order", id);
            if (order == null) return NotFound();

            
            var product = await _storage.GetEntityAsync<Product>("Product", order.ProductId);
            if (product != null)
            {
                product.StockAvailable += order.Quantity;
                await _storage.UpdateEntityAsync(product);

                var stockUpdate = new { ProductId = product.RowKey, StockLeft = product.StockAvailable };
                await _storage.SendStockUpdateAsync(JsonSerializer.Serialize(stockUpdate));
            }

            await _storage.DeleteEntityAsync<Order>(order.PartitionKey, order.RowKey);
            TempData["Message"] = "Order deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        
        [HttpGet]
        public async Task<JsonResult> GetProductPrice(string productId)
        {
            var product = await _storage.GetEntityAsync<Product>("Product", productId);
            if (product == null) return Json(new { success = false });
            return Json(new { success = true, price = product.Price, stock = product.StockAvailable });
        }

        private async Task PopulateDropdowns(OrderCreateViewModel model)
        {
            var customers = await _storage.GetAllEntitiesAsync<Customer>();
            var products = await _storage.GetAllEntitiesAsync<Product>();

            model.Customers = customers.Select(c => new SelectListItem
            {
                Value = c.RowKey,
                Text = $"{c.Name} {c.Surname} ({c.Username})"
            }).ToList();

            model.Products = products.Select(p => new SelectListItem
            {
                Value = p.RowKey,
                Text = $"{p.ProductName} (Stock: {p.StockAvailable})"
            }).ToList();
        }
    }
}