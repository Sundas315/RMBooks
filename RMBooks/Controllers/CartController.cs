using Microsoft.AspNetCore.Mvc;
using RMBooks.Models;
using Microsoft.AspNetCore.Http;
using System.Linq;

using RMBooks.Filters;
namespace RMBooks.Controllers
{
    [CustomerOnly]
    public class CartController : Controller
    {
        private readonly myContext _context;

        public CartController(myContext context)
        {
            _context = context;
        }

        private int? GetCustomerId()
        {
            return HttpContext.Session.GetInt32("cust_id");
        }

        [HttpPost]
        public IActionResult Add(int prod_id, int quantity = 1)
        {
            var custId = GetCustomerId();
            if (custId == null) return RedirectToAction("Login", "Customer");

            var existing = _context.tbl_cart
                .FirstOrDefault(c => c.cust_id == custId && c.prod_id == prod_id && c.cart_status == 0);

            if (existing != null)
            {
                existing.Book_quantity += quantity;
            }
            else
            {
                var item = new Cart
                {
                    prod_id = prod_id,
                    cust_id = custId.Value,
                    Book_quantity = quantity,
                    cart_status = 0
                };
                _context.tbl_cart.Add(item);
            }

            _context.SaveChanges();
            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult Index()
        {
            var custId = GetCustomerId();
            if (custId == null) return RedirectToAction("Login", "Customer");

            var items = _context.tbl_cart
                .Where(c => c.cust_id == custId && c.cart_status == 0)
                .Join(_context.tbl_book,
                      c => c.prod_id,
                      b => b.book_id,
                      (c, b) => new CartViewModel
                      {
                          CartId = c.cart_id,
                          ProductId = b.book_id,
                          Name = b.book_name,
                          Price = b.book_price,
                          Image = b.book_image,
                          Quantity = c.Book_quantity
                      })
                .ToList();

            return View(items);
        }

        [HttpPost]
        public IActionResult UpdateQuantity(int cart_id, int quantity)
        {
            var custId = GetCustomerId();
            if (custId == null) return RedirectToAction("Login", "Customer");

            var item = _context.tbl_cart.FirstOrDefault(c => c.cart_id == cart_id && c.cust_id == custId && c.cart_status == 0);
            if (item != null)
            {
                item.Book_quantity = quantity < 1 ? 1 : quantity;
                _context.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Remove(int cart_id)
        {
            var custId = GetCustomerId();
            if (custId == null) return RedirectToAction("Login", "Customer");

            var item = _context.tbl_cart.FirstOrDefault(c => c.cart_id == cart_id && c.cust_id == custId && c.cart_status == 0);
            if (item != null)
            {
                _context.tbl_cart.Remove(item);
                _context.SaveChanges();
            }
            return RedirectToAction("Index");
        }
    }

    public class CartViewModel
    {
        public int CartId { get; set; }
        public int ProductId { get; set; }
        public string Name { get; set; }
        public string Price { get; set; }
        public string Image { get; set; }
        public int Quantity { get; set; }
    }
}
