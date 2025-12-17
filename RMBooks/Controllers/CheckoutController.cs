using Microsoft.AspNetCore.Mvc;
using RMBooks.Models;
using Microsoft.AspNetCore.Http;
using System.Linq;
using System.Collections.Generic;

using RMBooks.Filters;
namespace RMBooks.Controllers
{
    [CustomerOnly]
    public class CheckoutController : Controller
    {
        private readonly myContext _context;

        public CheckoutController(myContext context)
        {
            _context = context;
        }

        private int? GetCustomerId()
        {
            return HttpContext.Session.GetInt32("cust_id");
        }

        [HttpGet]
        public IActionResult Index()
        {
            var custId = GetCustomerId();
            if (custId == null) return RedirectToAction("Login", "Customer");

            var cartItems = _context.tbl_cart
                .Where(c => c.cust_id == custId && c.cart_status == 0)
                .Join(_context.tbl_book,
                      c => c.prod_id,
                      b => b.book_id,
                      (c, b) => new CheckoutItem
                      {
                          ProductId = b.book_id,
                          Name = b.book_name,
                          PriceString = b.book_price,
                          Quantity = c.Book_quantity,
                          Image = b.book_image
                      })
                .ToList();

            return View(cartItems);
        }

        [HttpPost]
        public IActionResult Place(string address, string phone, string paymentMethod)
        {
            var custId = GetCustomerId();
            if (custId == null) return RedirectToAction("Login", "Customer");

            var cart = _context.tbl_cart
                .Where(c => c.cust_id == custId && c.cart_status == 0)
                .ToList();

            if (cart.Count == 0) return RedirectToAction("Index", "Cart");

            decimal total = 0m;
            var items = new List<OrderItem>();
            foreach (var c in cart)
            {
                var book = _context.tbl_book.FirstOrDefault(b => b.book_id == c.prod_id);
                if (book == null) continue;
                decimal price;
                if (!decimal.TryParse(book.book_price, out price)) price = 0m;
                total += price * c.Book_quantity;
                items.Add(new OrderItem
                {
                    ProductId = book.book_id,
                    Price = price,
                    Quantity = c.Book_quantity
                });
            }

            var order = new Order
            {
                CustomerId = custId.Value,
                Address = address,
                Phone = phone,
                PaymentMethod = string.IsNullOrWhiteSpace(paymentMethod) ? "COD" : paymentMethod,
                TotalAmount = total
            };

            _context.tbl_order.Add(order);
            _context.SaveChanges();

            foreach (var i in items)
            {
                i.OrderId = order.OrderId;
                _context.tbl_orderitems.Add(i);
            }
            _context.SaveChanges();

            foreach (var c in cart)
            {
                _context.tbl_cart.Remove(c);
            }
            _context.SaveChanges();

            return RedirectToAction("Success", new { id = order.OrderId });
        }

        [HttpGet]
        public IActionResult Success(int id)
        {
            var order = _context.tbl_order.FirstOrDefault(o => o.OrderId == id);
            if (order == null) return NotFound();

            var items = _context.tbl_orderitems
                .Where(oi => oi.OrderId == id)
                .Join(_context.tbl_book,
                      oi => oi.ProductId,
                      b => b.book_id,
                      (oi, b) => new CheckoutItem
                      {
                          ProductId = b.book_id,
                          Name = b.book_name,
                          PriceString = oi.Price.ToString(),
                          Quantity = oi.Quantity,
                          Image = b.book_image
                      })
                .ToList();

            ViewBag.Order = order;
            return View(items);
        }
    }

    public class CheckoutItem
    {
        public int ProductId { get; set; }
        public string Name { get; set; }
        public string PriceString { get; set; }
        public int Quantity { get; set; }
        public string Image { get; set; }
    }
}
