using Microsoft.AspNetCore.Mvc;
using ABCRetailers.Models;
using ABCRetailers.Services;

namespace ABCRetailers.Controllers
{
    public class UploadController : Controller
    {
        private readonly IAzureStorageService _storage;

        public UploadController(IAzureStorageService storage)
        {
            _storage = storage;
        }

        public IActionResult Index()
        {
            return View(new FileUploadModel());
        }

       [HttpPost]
        public async Task<IActionResult> Index(FileUploadModel model)
        {
            var fileName = await _storage.UploadToFileShareAsync(
                model.ProofOfPayment,
                "contracts",
                "payments"
            );

            TempData["Message"] = $"File uploaded successfully: {fileName}";
            return RedirectToAction("Index");
        }
        
        public async Task<IActionResult> Files()
        {
            var fileNames = await _storage.ListFilesAsync("contracts", "payments");
            ViewBag.FileNames = fileNames;
            return View();
        }

        public async Task<IActionResult> Download(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return BadRequest();

            var data = await _storage.DownloadFromFileShareAsync("contracts", fileName, "payments");
            return File(data, "application/octet-stream", fileName);
        }
    }
}