using Microsoft.AspNetCore.Mvc;

namespace Firmas.Controllers
{
    public class FirmaController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
