using Microsoft.AspNetCore.Mvc;
using RMBooks.Models;
using System.Linq;
using System.Collections.Generic;

namespace RMBooks.Controllers.Api
{
    [ApiController]
    [Route("api/orders")]
    public class OrdersApiController : ControllerBase
    {
        private readonly myContext _context;
        public OrdersApiController(myContext context) { _context = context; }

        [HttpGet]
        public IActionResult List([FromQuery] int custId)
        {
            if (custId <= 0) return BadRequest(new { message = "custId required" });
            var orders = _context.tbl_order.Where(o => o.CustomerId == custId).OrderByDescending(o => o.CreatedAt).ToList();
            return Ok(orders);
        }

        [HttpGet("{id:int}")]
        public IActionResult Details(int id, [FromQuery] int custId)
        {
            var order = _context.tbl_order.FirstOrDefault(o => o.OrderId == id && o.CustomerId == custId);
            if (order == null) return NotFound();
            var items = _context.tbl_orderitems.Where(i => i.OrderId == id)
                .Join(_context.tbl_book, i => i.ProductId, b => b.book_id, (i, b) => new
                {
                    productId = b.book_id,
                    name = b.book_name,
                    price = i.Price,
                    quantity = i.Quantity,
                    image = b.book_image
                }).ToList();
            return Ok(new { order, items });
        }

        [HttpPost]
        public IActionResult Place([FromBody] PlaceReq req)
        {
            if (req == null || req.custId <= 0 || string.IsNullOrWhiteSpace(req.address) || string.IsNullOrWhiteSpace(req.phone))
                return BadRequest(new { message = "Invalid request" });

            var cart = _context.tbl_cart.Where(c => c.cust_id == req.custId && c.cart_status == 0).ToList();
            if (cart.Count == 0) return BadRequest(new { message = "Cart empty" });

            decimal total = 0m;
            var items = new List<OrderItem>();
            foreach (var c in cart)
            {
                var book = _context.tbl_book.FirstOrDefault(b => b.book_id == c.prod_id);
                if (book == null) continue;
                decimal price;
                if (!decimal.TryParse(book.book_price, out price)) price = 0m;
                total += price * c.Book_quantity;
                items.Add(new OrderItem { ProductId = book.book_id, Price = price, Quantity = c.Book_quantity });
            }

            var order = new Order
            {
                CustomerId = req.custId,
                Address = req.address,
                Phone = req.phone,
                PaymentMethod = string.IsNullOrWhiteSpace(req.paymentMethod) ? "COD" : req.paymentMethod,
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

            return Ok(new { orderId = order.OrderId });
        }
    }

    public class PlaceReq { public int custId { get; set; } public string address { get; set; } public string phone { get; set; } public string paymentMethod { get; set; } }
}
