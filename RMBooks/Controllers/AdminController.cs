using Microsoft.AspNetCore.Mvc;
using RMBooks.Models;
using Microsoft.AspNetCore.Http;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using RMBooks.Filters;

namespace RMBooks.Controllers
{
    [AdminOnly]
    public class AdminController : Controller
    {
        private readonly myContext _context;

        public AdminController(myContext context)
        {
            _context = context;
        }

        // SESSION CHECK
        private bool IsAdminLoggedIn()
        {
            return HttpContext.Session.GetInt32("admin_id") != null;
        }

        // DASHBOARD - UPDATED VERSION
        public IActionResult Dashboard()
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");

            ViewBag.TotalBooks = _context.tbl_book.Count();
            ViewBag.TotalCustomers = _context.tbl_Customer.Count();
            ViewBag.TotalCategories = _context.tbl_Category.Count();

            // New statistics for enhanced dashboard
            ViewBag.TotalOrders = _context.tbl_order.Count();
            ViewBag.TotalRevenue = _context.tbl_order.Sum(o => o.TotalAmount);
            ViewBag.AvgOrderValue = _context.tbl_order.Any() ? _context.tbl_order.Average(o => o.TotalAmount) : 0;

            // Get recent orders with customer names
            var recentOrders = _context.tbl_order
                .OrderByDescending(o => o.CreatedAt)
                .Take(5)
                .Join(_context.tbl_Customer,
                      o => o.CustomerId,
                      c => c.customer_id,
                      (o, c) => new
                      {
                          OrderId = o.OrderId,
                          CustomerName = c.customer_name,
                          CustomerId = o.CustomerId,
                          TotalAmount = o.TotalAmount,
                          CreatedAt = o.CreatedAt,
                          Status = "Pending"
                      })
                .ToList();

            ViewBag.RecentOrders = recentOrders;

            return View();
        }

        // SETTINGS PAGE
        public IActionResult Settings()
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");

            // Get admin details from session
            var adminId = HttpContext.Session.GetInt32("admin_id");
            var admin = _context.Admins.FirstOrDefault(a => a.admin_id == adminId);

            return View(admin);
        }

        [HttpPost]
        public IActionResult ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");

            var adminId = HttpContext.Session.GetInt32("admin_id");
            var admin = _context.Admins.FirstOrDefault(a => a.admin_id == adminId);

            if (admin == null) return RedirectToAction("Settings");

            // Check current password
            if (admin.admin_password != currentPassword)
            {
                TempData["Error"] = "Current password is incorrect";
                return RedirectToAction("Settings");
            }

            // Check if new passwords match
            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "New passwords do not match";
                return RedirectToAction("Settings");
            }

            // Update password
            admin.admin_password = newPassword;
            _context.SaveChanges();

            TempData["Success"] = "Password changed successfully!";
            return RedirectToAction("Settings");
        }

        [HttpPost]
        public IActionResult UpdateProfile(IFormFile adminImage, string adminName)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");

            var adminId = HttpContext.Session.GetInt32("admin_id");
            var admin = _context.Admins.FirstOrDefault(a => a.admin_id == adminId);

            if (admin == null) return RedirectToAction("Settings");

            // Handle image upload
            if (adminImage != null && adminImage.Length > 0)
            {
                string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "admin");
                if (!Directory.Exists(uploadDir))
                    Directory.CreateDirectory(uploadDir);

                string fileName = Guid.NewGuid() + Path.GetExtension(adminImage.FileName);
                string path = Path.Combine(uploadDir, fileName);

                using (var stream = new FileStream(path, FileMode.Create))
                {
                    adminImage.CopyTo(stream);
                }
                admin.admin_image = fileName;

                // Update session
                HttpContext.Session.SetString("admin_image", fileName);
            }

            // Update name if provided
            if (!string.IsNullOrWhiteSpace(adminName))
            {
                admin.admin_name = adminName;
                HttpContext.Session.SetString("admin_name", adminName);
            }

            _context.SaveChanges();
            TempData["Success"] = "Profile updated successfully!";

            return RedirectToAction("Settings");
        }

        // LOGOUT - UPDATED VERSION
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Home");
        }

        // --------- BOOK ---------
        [HttpGet]
        public IActionResult AddBook()
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");

            ViewBag.Categories = _context.tbl_Category.ToList();
            return View();
        }

        [HttpPost]
        public IActionResult AddBook(Book book, IFormFile bookImage)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");

            // Remove book_image validation since we handle it manually
            ModelState.Remove("book_image");

            // Handle image upload
            if (bookImage != null && bookImage.Length > 0)
            {
                string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
                if (!Directory.Exists(uploadDir))
                    Directory.CreateDirectory(uploadDir);

                string fileName = Guid.NewGuid() + Path.GetExtension(bookImage.FileName);
                string path = Path.Combine(uploadDir, fileName);

                using (var stream = new FileStream(path, FileMode.Create))
                {
                    bookImage.CopyTo(stream);
                }
                book.book_image = fileName;
            }
            else
            {
                // Add error for bookImage field (not book_image)
                ModelState.AddModelError("bookImage", "Book image is required");
            }

            // Other validations
            if (string.IsNullOrWhiteSpace(book.book_name))
                ModelState.AddModelError("book_name", "Book name is required");

            if (string.IsNullOrWhiteSpace(book.book_price))
                ModelState.AddModelError("book_price", "Price is required");
            else
            {
                decimal _price;
                if (!decimal.TryParse(book.book_price, out _price))
                    ModelState.AddModelError("book_price", "Price must be a number");
                else
                {
                    // normalize price format
                    book.book_price = _price.ToString();
                }
            }

            if (string.IsNullOrWhiteSpace(book.book_description))
                ModelState.AddModelError("book_description", "Description is required");

            if (book.cat_id <= 0)
                ModelState.AddModelError("cat_id", "Category is required");

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = _context.tbl_Category.ToList();
                return View(book);
            }

            try
            {
                _context.tbl_book.Add(book);
                _context.SaveChanges();
                TempData["Success"] = "Book added successfully!";
            }
            catch (Exception ex)
            {
                string err = ex.Message;
                if (ex.InnerException != null) err += " | " + ex.InnerException.Message;
                ViewBag.Categories = _context.tbl_Category.ToList();
                TempData["Error"] = "Failed to add book: " + err;
                return View(book);
            }

            return RedirectToAction("BookList");
        }

        public IActionResult BookList()
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");

            // Join books with category name
            var books = _context.tbl_book
                        .Join(_context.tbl_Category,
                              b => b.cat_id,
                              c => c.category_id,
                              (b, c) => new BookViewModel
                              {
                                  BookId = b.book_id,
                                  BookName = b.book_name,
                                  BookPrice = b.book_price,
                                  BookDescription = b.book_description,
                                  BookImage = b.book_image,
                                  CategoryName = c.category_name
                              })
                        .ToList();

            return View(books);
        }

        [HttpGet]
        public IActionResult EditBook(int id)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");
            var book = _context.tbl_book.FirstOrDefault(b => b.book_id == id);
            if (book == null) return NotFound();
            ViewBag.Categories = _context.tbl_Category.ToList();
            return View(book);
        }

        [HttpPost]
        public IActionResult EditBook(Book book, IFormFile bookImage)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");

            // Remove book_image validation for edit
            ModelState.Remove("book_image");

            if (string.IsNullOrWhiteSpace(book.book_name))
                ModelState.AddModelError("book_name", "Book name is required");

            if (string.IsNullOrWhiteSpace(book.book_price))
                ModelState.AddModelError("book_price", "Price is required");
            else
            {
                decimal _price;
                if (!decimal.TryParse(book.book_price, out _price))
                {
                    var cleaned = new string((book.book_price ?? "").Where(ch => char.IsDigit(ch) || ch == '.').ToArray());
                    if (decimal.TryParse(cleaned, out _price))
                    {
                        book.book_price = cleaned;
                    }
                    else
                    {
                        ModelState.AddModelError("book_price", "Price must be a number");
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(book.book_description))
                ModelState.AddModelError("book_description", "Description is required");

            if (book.cat_id <= 0)
                ModelState.AddModelError("cat_id", "Category is required");

            var existing = _context.tbl_book.FirstOrDefault(b => b.book_id == book.book_id);
            if (existing == null) return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = _context.tbl_Category.ToList();
                return View(book);
            }

            // Handle image upload only if new image is provided
            if (bookImage != null && bookImage.Length > 0)
            {
                string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
                if (!Directory.Exists(uploadDir))
                    Directory.CreateDirectory(uploadDir);

                string fileName = Guid.NewGuid() + Path.GetExtension(bookImage.FileName);
                string path = Path.Combine(uploadDir, fileName);

                using (var stream = new FileStream(path, FileMode.Create))
                {
                    bookImage.CopyTo(stream);
                }
                existing.book_image = fileName;
            }

            existing.book_name = book.book_name ?? existing.book_name;
            existing.book_price = book.book_price ?? existing.book_price;
            existing.book_description = book.book_description ?? existing.book_description;
            existing.cat_id = book.cat_id;

            _context.SaveChanges();
            TempData["Success"] = "Book updated successfully!";

            return RedirectToAction("BookList");
        }

        [HttpPost]
        public IActionResult DeleteBook(int id)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");
            var book = _context.tbl_book.FirstOrDefault(b => b.book_id == id);
            if (book != null)
            {
                _context.tbl_book.Remove(book);
                _context.SaveChanges();
                TempData["Success"] = "Book deleted successfully!";
            }
            return RedirectToAction("BookList");
        }

        // --------- CATEGORY ---------
        [HttpGet]
        public IActionResult AddCategory()
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");
            return View();
        }

        [HttpPost]
        public IActionResult AddCategory(Category cat)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");
            if (!ModelState.IsValid) return View(cat);

            _context.tbl_Category.Add(cat);
            _context.SaveChanges();
            TempData["Success"] = "Category added successfully!";

            return RedirectToAction("CategoryList");
        }

        public IActionResult CategoryList()
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");
            var categories = _context.tbl_Category.ToList();
            return View(categories);
        }

        [HttpGet]
        public IActionResult EditCategory(int id)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");
            var cat = _context.tbl_Category.FirstOrDefault(c => c.category_id == id);
            if (cat == null) return NotFound();
            return View(cat);
        }

        [HttpPost]
        public IActionResult EditCategory(Category cat)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");
            if (!ModelState.IsValid) return View(cat);

            var existing = _context.tbl_Category.FirstOrDefault(c => c.category_id == cat.category_id);
            if (existing == null) return NotFound();

            existing.category_name = cat.category_name;
            _context.SaveChanges();
            TempData["Success"] = "Category updated successfully!";

            return RedirectToAction("CategoryList");
        }

        public IActionResult DeleteCategory(int id)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");
            var cat = _context.tbl_Category.FirstOrDefault(c => c.category_id == id);
            if (cat != null)
            {
                _context.tbl_Category.Remove(cat);
                _context.SaveChanges();
                TempData["Success"] = "Category deleted successfully!";
            }
            return RedirectToAction("CategoryList");
        }

        // --------- CUSTOMERS ---------
        public IActionResult Customers()
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");

            var cust = _context.tbl_Customer.ToList();  // List<Customer>
            return View(cust);
        }

        [HttpGet]
        public IActionResult EditCustomer(int id)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");

            var customer = _context.tbl_Customer.FirstOrDefault(c => c.customer_id == id);
            if (customer == null) return NotFound();

            return View(customer);
        }

        [HttpPost]
        public IActionResult EditCustomer(int id, Customer customer)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");

            var existingCustomer = _context.tbl_Customer.FirstOrDefault(c => c.customer_id == id);
            if (existingCustomer == null) return NotFound();

            // Update customer details
            existingCustomer.customer_name = customer.customer_name;
            existingCustomer.customer_email = customer.customer_email;
            existingCustomer.customer_phone = customer.customer_phone;
            existingCustomer.customer_gander = customer.customer_gander;
            existingCustomer.customer_country = customer.customer_country;
            existingCustomer.customer_city = customer.customer_city;
            existingCustomer.customer_address = customer.customer_address;

            _context.SaveChanges();
            TempData["Success"] = "Customer updated successfully!";

            return RedirectToAction("Customers");
        }

        [HttpPost]
        public IActionResult DeleteCustomer(int id)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");

            var customer = _context.tbl_Customer.FirstOrDefault(c => c.customer_id == id);
            if (customer != null)
            {
                _context.tbl_Customer.Remove(customer);
                _context.SaveChanges();
                TempData["Success"] = "Customer deleted successfully!";
            }

            return RedirectToAction("Customers");
        }


        // --------- ORDERS ---------
        public IActionResult Orders()
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");

            // Get all orders with customer information
            var orders = _context.tbl_order
                .Join(_context.tbl_Customer,
                      o => o.CustomerId,
                      c => c.customer_id,
                      (o, c) => new OrderViewModel
                      {
                          OrderId = o.OrderId,
                          CreatedAt = o.CreatedAt,
                          CustomerName = c.customer_name,
                          CustomerEmail = c.customer_email,
                          Phone = o.Phone,
                          Address = o.Address,
                          PaymentMethod = o.PaymentMethod,
                          TotalAmount = o.TotalAmount,
                          Status = "Pending"
                      })
                .OrderByDescending(o => o.CreatedAt)
                .ToList();

            // Get order items for each order
            foreach (var order in orders)
            {
                var orderItems = _context.tbl_orderitems
                    .Where(oi => oi.OrderId == order.OrderId)
                    .Join(_context.tbl_book,
                          oi => oi.ProductId,
                          b => b.book_id,
                          (oi, b) => new OrderItemViewModel
                          {
                              BookName = b.book_name,
                              Price = oi.Price,
                              Quantity = oi.Quantity,
                              BookImage = b.book_image
                          })
                    .ToList();

                order.OrderItems = orderItems;
            }

            return View(orders);
        }

        [HttpGet]
        public IActionResult OrderDetails(int id)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");

            var order = _context.tbl_order
                .Join(_context.tbl_Customer,
                      o => o.CustomerId,
                      c => c.customer_id,
                      (o, c) => new { Order = o, Customer = c })
                .FirstOrDefault(x => x.Order.OrderId == id);

            if (order == null) return NotFound();

            var orderViewModel = new OrderViewModel
            {
                OrderId = order.Order.OrderId,
                CreatedAt = order.Order.CreatedAt,
                CustomerName = order.Customer.customer_name,
                CustomerEmail = order.Customer.customer_email,
                Phone = order.Order.Phone,
                Address = order.Order.Address,
                PaymentMethod = order.Order.PaymentMethod,
                TotalAmount = order.Order.TotalAmount,
                Status = "Pending"
            };

            // Get order items
            var orderItems = _context.tbl_orderitems
                .Where(oi => oi.OrderId == id)
                .Join(_context.tbl_book,
                      oi => oi.ProductId,
                      b => b.book_id,
                      (oi, b) => new OrderItemViewModel
                      {
                          BookName = b.book_name,
                          Price = oi.Price,
                          Quantity = oi.Quantity,
                          BookImage = b.book_image
                      })
                .ToList();

            orderViewModel.OrderItems = orderItems;

            return View(orderViewModel);
        }

        [HttpPost]
        public IActionResult UpdateOrderStatus(int orderId, string status)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");

            // If you have status field in Order table, update it here
            // var order = _context.tbl_order.FirstOrDefault(o => o.OrderId == orderId);
            // if (order != null)
            // {
            //     order.Status = status;
            //     _context.SaveChanges();
            //     TempData["Success"] = $"Order #{orderId} status updated to {status}";
            // }

            TempData["Success"] = $"Order #{orderId} would be updated to {status}";
            return RedirectToAction("Orders");
        }

        [HttpPost]
        public IActionResult DeleteOrder(int orderId)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login", "Home");

            // First delete order items
            var orderItems = _context.tbl_orderitems.Where(oi => oi.OrderId == orderId).ToList();
            _context.tbl_orderitems.RemoveRange(orderItems);

            // Then delete the order
            var order = _context.tbl_order.FirstOrDefault(o => o.OrderId == orderId);
            if (order != null)
            {
                _context.tbl_order.Remove(order);
                _context.SaveChanges();
                TempData["Success"] = $"Order #{orderId} has been deleted successfully!";
            }

            return RedirectToAction("Orders");
        }
    }
}