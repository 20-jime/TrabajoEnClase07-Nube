using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Parqueo.Mvc.Models;

namespace Parqueo.Mvc.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => RedirectToAction("Index", "Graficas");

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
