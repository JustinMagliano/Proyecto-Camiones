using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace prueba.Controllers
{
    [AllowAnonymous]
    public class HomeController : Controller
    {
        public IActionResult Error()
        {
            ViewBag.ErrorMensaje = "Ocurrió un error inesperado. Intente nuevamente.";
            return View("~/Views/Shared/Error.cshtml");
        }
    }
}
