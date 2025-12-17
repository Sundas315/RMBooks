using Microsoft.AspNetCore.Mvc;
using RMBooks.Models;
using Microsoft.AspNetCore.Http;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace RMBooks.Controllers
{
    public class CustomerController : Controller
    {
        private readonly myContext _context;

        public CustomerController(myContext context)
        {
            _context = context;
        }

        // ----------------------------------------------------
        //                HOMEPAGE + SEARCH + CATEGORY
        // ----------------------------------------------------
        public IActionResult Index(string q, int? category, decimal? minPrice, decimal? maxPrice, int page = 1, int pageSize = 8)
        {
            // Load all categories for left menu
            var categories = _context.tbl_Category.ToList();
            ViewBag.Categories = categories;

            // Base query
            var booksQuery = _context.tbl_book.AsQueryable();

            // Category filter
            if (category.HasValue && category.Value > 0)
            {
                booksQuery = booksQuery.Where(b => b.cat_id == category.Value);
                ViewBag.ActiveCategory = category.Value;
            }

            // Search filter
            if (!string.IsNullOrWhiteSpace(q))
            {
                string qq = q.Trim();
                booksQuery = booksQuery.Where(b => b.book_name.Contains(qq));
                ViewBag.SearchQuery = qq;
            }

            // Join books + category names
            var booksJoined = booksQuery
                .Join(_context.tbl_Category,
                      b => b.cat_id,
                      c => c.category_id,
                      (b, c) => new { Book = b, CategoryName = c.category_name })
                .ToList();

            if (minPrice.HasValue || maxPrice.HasValue)
            {
                booksJoined = booksJoined.Where(x =>
                {
                    decimal price;
                    if (!decimal.TryParse(x.Book.book_price, out price)) price = 0m;
                    bool okMin = !minPrice.HasValue || price >= minPrice.Value;
                    bool okMax = !maxPrice.HasValue || price <= maxPrice.Value;
                    return okMin && okMax;
                }).ToList();
            }

            int totalItems = booksJoined.Count;
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages && totalPages > 0) page = totalPages;
            var books = booksJoined.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            ViewBag.Books = books;
            ViewBag.Page = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;

            return View();
        }

        // ----------------------------------------------------
        //                      REGISTER
        // ----------------------------------------------------
        [HttpGet]
        public IActionResult Register() => View();

        [HttpPost]
        public IActionResult Register(Customer cust, IFormFile customer_image)
        {
            // Remove customer_image validation since we handle it manually
            ModelState.Remove("customer_image");

            // fallback: sometimes IFormFile is null but Request.Form.Files contains the uploaded file
            if ((customer_image == null || customer_image.Length == 0) && Request?.Form?.Files?.Count > 0)
            {
                customer_image = Request.Form.Files[0];
            }

            // Handle image upload
            if (customer_image != null && customer_image.Length > 0)
            {
                string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "customers");
                if (!Directory.Exists(uploadDir))
                    Directory.CreateDirectory(uploadDir);

                string fileName = Guid.NewGuid() + Path.GetExtension(customer_image.FileName);
                string path = Path.Combine(uploadDir, fileName);

                using (var stream = new FileStream(path, FileMode.Create))
                {
                    customer_image.CopyTo(stream);
                }

                cust.customer_image = fileName;
            }
            else
            {
                // Add error for customer_image file field (not customer_image property)
                ModelState.AddModelError("customerImage", "Profile image is required");
            }

            // Email duplicate check
            if (_context.tbl_Customer.Any(c => c.customer_email == cust.customer_email))
            {
                ModelState.AddModelError("customer_email", "Email already exists");
            }

            if (!ModelState.IsValid)
            {
                if (Request?.Form?.Files?.Count > 0 && customer_image == null)
                {
                    ModelState.AddModelError(string.Empty, "File(s) were uploaded but could not be bound to the file parameter. Please try again.");
                }
                return View(cust);
            }

            if (cust.role_id == 0) cust.role_id = 2;

            try
            {
                _context.tbl_Customer.Add(cust);
                _context.SaveChanges();
                TempData["Success"] = "Registration successful. Please login.";
            }
            catch (Exception ex)
            {
                string err = ex.Message;
                if (ex.InnerException != null) err += " | " + ex.InnerException.Message;
                ModelState.AddModelError(string.Empty, err);
                TempData["Error"] = "Registration failed: " + err;
                return View(cust);
            }

            if (HttpContext.Session.GetInt32("admin_id") != null)
            {
                return RedirectToAction("Customers", "Admin");
            }
            return RedirectToAction("Login");
        }

        // ----------------------------------------------------
        //                        LOGIN
        // ----------------------------------------------------
        [HttpGet]
        public IActionResult Login() => View();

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
                HttpContext.Session.SetString("admin_image", admin.admin_image ?? "");

                return RedirectToAction("Dashboard", "Admin");
            }

            // ----- Check Customer -----
            var cust = _context.tbl_Customer
                .FirstOrDefault(c => c.customer_email == email && c.customer_password == password);

            if (cust != null)
            {
                HttpContext.Session.SetInt32("cust_id", cust.customer_id);
                HttpContext.Session.SetString("cust_name", cust.customer_name);
                HttpContext.Session.SetString("cust_image", cust.customer_image ?? ""); // ✅ YAHAN ADD KARNA HAI

                return RedirectToAction("Index", "Customer");
            }

            // ----- Invalid -----
            ViewBag.Error = "Invalid Email or Password";
            return View();
        }

        // ----------------------------------------------------
        //                       LOGOUT
        // ----------------------------------------------------
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index");
        }

        // ----------------------------------------------------
        //                     BOOK DETAILS
        // ----------------------------------------------------
        public IActionResult BookDetails(int id)
        {
            var bookWithCategory = _context.tbl_book
                .Join(_context.tbl_Category,
                      b => b.cat_id,
                      c => c.category_id,
                      (b, c) => new { Book = b, CategoryName = c.category_name })
                .FirstOrDefault(x => x.Book.book_id == id);

            if (bookWithCategory == null)
                return NotFound();

            ViewBag.CategoryName = bookWithCategory.CategoryName;

            return View(bookWithCategory.Book);
        }

        // ----------------------------------------------------
        //                     CUSTOMER DASHBOARD
        // ----------------------------------------------------
        public IActionResult Dashboard()
        {
            var custId = HttpContext.Session.GetInt32("cust_id");
            if (custId == null) return RedirectToAction("Login");
            var customer = _context.tbl_Customer.FirstOrDefault(c => c.customer_id == custId);
            ViewBag.Customer = customer;
            var ordersCount = _context.tbl_order.Count(o => o.CustomerId == custId);
            ViewBag.OrdersCount = ordersCount;
            return View();
        }

        // ----------------------------------------------------
        //                     EDIT PROFILE
        // ----------------------------------------------------
        [HttpGet]
        public IActionResult EditProfile()
        {
            var custId = HttpContext.Session.GetInt32("cust_id");
            if (custId == null) return RedirectToAction("Login");

            var customer = _context.tbl_Customer.FirstOrDefault(c => c.customer_id == custId);
            if (customer == null) return RedirectToAction("Login");

            return View(customer);
        }

        [HttpPost]
        public IActionResult EditProfile(Customer customer, IFormFile customer_image)
        {
            var custId = HttpContext.Session.GetInt32("cust_id");
            if (custId == null) return RedirectToAction("Login");

            var existingCustomer = _context.tbl_Customer.FirstOrDefault(c => c.customer_id == custId);
            if (existingCustomer == null) return RedirectToAction("Login");

            // Remove validation for image since we handle it manually
            ModelState.Remove("customer_image");

            // Handle image upload
            if (customer_image != null && customer_image.Length > 0)
            {
                string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "customers");
                if (!Directory.Exists(uploadDir))
                    Directory.CreateDirectory(uploadDir);

                string fileName = Guid.NewGuid() + Path.GetExtension(customer_image.FileName);
                string path = Path.Combine(uploadDir, fileName);

                using (var stream = new FileStream(path, FileMode.Create))
                {
                    customer_image.CopyTo(stream);
                }

                existingCustomer.customer_image = fileName;
                HttpContext.Session.SetString("cust_image", fileName);
            }

            // Update other fields
            existingCustomer.customer_name = customer.customer_name ?? existingCustomer.customer_name;
            existingCustomer.customer_phone = customer.customer_phone ?? existingCustomer.customer_phone;
            existingCustomer.customer_gander = customer.customer_gander ?? existingCustomer.customer_gander;
            existingCustomer.customer_country = customer.customer_country ?? existingCustomer.customer_country;
            existingCustomer.customer_city = customer.customer_city ?? existingCustomer.customer_city;
            existingCustomer.customer_address = customer.customer_address ?? existingCustomer.customer_address;

            _context.SaveChanges();
            TempData["Success"] = "Profile updated successfully!";

            return RedirectToAction("Dashboard");
        }

        // ----------------------------------------------------
        //                     SETTINGS
        // ----------------------------------------------------
        [HttpGet]
        public IActionResult Settings()
        {
            var custId = HttpContext.Session.GetInt32("cust_id");
            if (custId == null) return RedirectToAction("Login");

            var customer = _context.tbl_Customer.FirstOrDefault(c => c.customer_id == custId);
            if (customer == null) return RedirectToAction("Login");

            return View(customer);
        }

        // ----------------------------------------------------
        //                   CHANGE PASSWORD
        // ----------------------------------------------------
        [HttpGet]
        public IActionResult ChangePassword()
        {
            var custId = HttpContext.Session.GetInt32("cust_id");
            if (custId == null) return RedirectToAction("Login");

            return View();
        }

        [HttpPost]
        public IActionResult ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            var custId = HttpContext.Session.GetInt32("cust_id");
            if (custId == null) return RedirectToAction("Login");

            var customer = _context.tbl_Customer.FirstOrDefault(c => c.customer_id == custId);
            if (customer == null) return RedirectToAction("Login");

            // Check current password
            if (customer.customer_password != currentPassword)
            {
                TempData["Error"] = "Current password is incorrect";
                return RedirectToAction("ChangePassword");
            }

            // Check if new passwords match
            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "New passwords do not match";
                return RedirectToAction("ChangePassword");
            }

            // Update password
            customer.customer_password = newPassword;
            _context.SaveChanges();

            TempData["Success"] = "Password changed successfully!";
            return RedirectToAction("Dashboard");
        }

        // ----------------------------------------------------
        //                     WISHLIST
        // ----------------------------------------------------
        [HttpGet]
        public IActionResult Wishlist()
        {
            var custId = HttpContext.Session.GetInt32("cust_id");
            if (custId == null) return RedirectToAction("Login");

            // For now, return a simple view
            // You can implement wishlist functionality later
            return View();
        }

        // ----------------------------------------------------
        //                     SUPPORT
        // ----------------------------------------------------
        [HttpGet]
        public IActionResult Support()
        {
            var custId = HttpContext.Session.GetInt32("cust_id");
            if (custId == null) return RedirectToAction("Login");

            return View();
        }

        // ----------------------------------------------------
        //                   ORDER HISTORY
        // ----------------------------------------------------
        public IActionResult OrderHistory()
        {
            var custId = HttpContext.Session.GetInt32("cust_id");
            if (custId == null) return RedirectToAction("Login");
            var orders = _context.tbl_order
                .Where(o => o.CustomerId == custId)
                .OrderByDescending(o => o.CreatedAt)
                .ToList();
            return View(orders);
        }

        // ----------------------------------------------------
        //                   ORDER DETAILS
        // ----------------------------------------------------
        public IActionResult OrderDetails(int id)
        {
            var custId = HttpContext.Session.GetInt32("cust_id");
            if (custId == null) return RedirectToAction("Login");
            var order = _context.tbl_order.FirstOrDefault(o => o.OrderId == id && o.CustomerId == custId);
            if (order == null) return NotFound();
            var items = _context.tbl_orderitems
                .Where(oi => oi.OrderId == id)
                .Join(_context.tbl_book,
                      oi => oi.ProductId,
                      b => b.book_id,
                      (oi, b) => new { Item = oi, Book = b })
                .ToList();
            ViewBag.Order = order;
            ViewBag.Items = items;
            return View();
        }
        
        
        // ----------------------------------------------------
        //                   UPDATE PROFILE PICTURE
        // ----------------------------------------------------
        [HttpPost]
        public IActionResult UpdateProfilePicture(IFormFile customer_image)
        {
            var custId = HttpContext.Session.GetInt32("cust_id");
            if (custId == null) return Json(new { success = false, message = "Not logged in" });

            var customer = _context.tbl_Customer.FirstOrDefault(c => c.customer_id == custId);
            if (customer == null) return Json(new { success = false, message = "Customer not found" });

            if (customer_image == null || customer_image.Length == 0)
            {
                return Json(new { success = false, message = "No image selected" });
            }

            string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "customers");
            if (!Directory.Exists(uploadDir))
                Directory.CreateDirectory(uploadDir);

            string fileName = Guid.NewGuid() + Path.GetExtension(customer_image.FileName);
            string path = Path.Combine(uploadDir, fileName);

            using (var stream = new FileStream(path, FileMode.Create))
            {
                customer_image.CopyTo(stream);
            }

            // Delete old image if exists
            if (!string.IsNullOrEmpty(customer.customer_image))
            {
                var oldPath = Path.Combine(uploadDir, customer.customer_image);
                if (System.IO.File.Exists(oldPath))
                {
                    System.IO.File.Delete(oldPath);
                }
            }

            customer.customer_image = fileName;
            _context.SaveChanges();

            // Update session
            HttpContext.Session.SetString("cust_image", fileName);

            return Json(new
            {
                success = true,
                message = "Profile picture updated",
                imageUrl = $"/images/customers/{fileName}"
            });
        }
    }
}