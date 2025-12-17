using Microsoft.AspNetCore.Mvc;
using RMBooks.Models;
using Microsoft.AspNetCore.Http;
using System.Linq;

public class HomeController : Controller
{
    private readonly myContext _context;

    public HomeController(myContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    public IActionResult Login(string email, string password)
    {
        // ----- Check Admin -----
        var admin = _context.Admins
            .FirstOrDefault(a => a.admin_email == email && a.admin_password == password);

        if (admin != null)
        {
            HttpContext.Session.SetInt32("admin_id", admin.admin_id);
            HttpContext.Session.SetString("admin_name", admin.admin_name);
            HttpContext.Session.SetString("admin_image", admin.admin_image ?? ""); // ← YE LINE ADD KARNA HAI

            return RedirectToAction("Dashboard", "Admin");
        }

        // ----- Check Customer -----
        var cust = _context.tbl_Customer
            .FirstOrDefault(c => c.customer_email == email && c.customer_password == password);

        if (cust != null)
        {
            HttpContext.Session.SetInt32("cust_id", cust.customer_id);
            HttpContext.Session.SetString("cust_name", cust.customer_name);
            HttpContext.Session.SetString("cust_image", cust.customer_image ?? ""); // Optional: Customer image bhi

            return RedirectToAction("Index", "Customer");
        }

        ViewBag.Error = "Invalid Email or Password";
        return View();
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }
}