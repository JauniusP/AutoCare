using Microsoft.AspNetCore.Mvc;

namespace AutoCare.Controllers;

public class MaintenancePageController : Controller
{
    [HttpGet("/maintenance")]
    public IActionResult Index()
    {
        return View();
    }
}