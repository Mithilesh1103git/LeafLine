using Microsoft.AspNetCore.Mvc;

namespace LeafLine.Controllers;

/// <summary>Public, step-by-step walkthrough for shoppers. Needs no sign-in.</summary>
public class GuideController : Controller
{
    public IActionResult Index()
    {
        ViewData["Title"] = "How to use LeafLine | LeafLine";
        return View();
    }
}
