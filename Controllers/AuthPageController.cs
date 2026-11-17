using Microsoft.AspNetCore.Mvc;

namespace AutoCare.Controllers;

public class AuthPageController : Controller
{
    [HttpGet("/login")]
    public IActionResult Login()
    {
        return View();
    }

    [HttpGet("/register")]
    public IActionResult Register()
    {
        return View();
    }
}