using LeafLine.Models.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeafLine.Controllers;

/// <summary>Public Contact Us page. Shows the details the admin maintains.</summary>
public class ContactController : Controller
{
    private readonly ApplicationDbContext _db;

    public ContactController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Contact us | LeafLine";

        var contact = await _db.StoreContacts.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == StoreContact.SingletonId);

        return View(contact);
    }
}
