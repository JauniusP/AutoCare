using Microsoft.AspNetCore.Mvc;

namespace AutoCare.Controllers;

public class CarsPageController : Controller
{
    [HttpGet("/cars")]
    public IActionResult Index()
    {
        return View();
    }

    [HttpGet("/cars/{id:int}")]
    public IActionResult Details(int id)
    {
        ViewData["CarId"] = id;

        return View();
    }
}