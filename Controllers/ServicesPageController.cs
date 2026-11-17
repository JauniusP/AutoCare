using Microsoft.AspNetCore.Mvc;

namespace AutoCare.Controllers;

public class ServicesPageController : Controller
{
    [HttpGet("/services")]
    public IActionResult Index()
    {
        return View();
    }
}