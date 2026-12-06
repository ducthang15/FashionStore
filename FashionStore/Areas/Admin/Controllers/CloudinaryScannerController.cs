
using FashionStore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FashionStore.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme", Roles = "Admin")]
    public class CloudinaryScannerController : Controller
    {
        private readonly CloudinaryScanService _scanner;
        public CloudinaryScannerController(CloudinaryScanService scanner)
        {
            _scanner = scanner;
        }
        [HttpGet]
        public IActionResult Index()
        {
            return View(new List<CloudinaryAsset>());
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Scan()
        {
            try
            {
                var assets = await _scanner.ScanAsync();
                return View("Index", assets);
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View("Index", new List<CloudinaryAsset>());
            }
        }
    }
}
