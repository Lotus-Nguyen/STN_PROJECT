using Microsoft.AspNetCore.Mvc;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null)
                return RedirectToAction("Login", "Account");

            if (SessionHelper.IsAdmin(user))
                return RedirectToAction("Index", "Admin");

            if (SessionHelper.IsManager(user))
                return RedirectToAction("Index", "NhanSu");

            return RedirectToAction("Index", "DuAnCuaToi");
        }
    }
}
