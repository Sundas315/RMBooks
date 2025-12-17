using Microsoft.AspNetCore.Mvc;
using RMBooks.Models;
using System.Linq;

namespace RMBooks.Controllers.Api
{
    [ApiController]
    [Route("api/cart")]
    public class CartApiController : ControllerBase
    {
        private readonly myContext _context;
        public CartApiController(myContext context) { _context = context; }

        [HttpGet]
        public IActionResult Get([FromQuery] int custId)
        {
            if (custId <= 0) return BadRequest(new { message = "custId required" });
            var items = _context.tbl_cart.Where(c => c.cust_id == custId && c.cart_status == 0)
                .Join(_context.tbl_book,
                      c => c.prod_id,
                      b => b.book_id,
                      (c, b) => new
                      {
                          cartId = c.cart_id,
                          productId = b.book_id,
                          name = b.book_name,
                          price = b.book_price,
                          image = b.book_image,
                          quantity = c.Book_quantity
                      }).ToList();
            return Ok(items);
        }

        [HttpPost("add")]
        public IActionResult Add([FromBody] AddReq req)
        {
            if (req == null || req.custId <= 0 || req.prodId <= 0) return BadRequest(new { message = "custId and prodId required" });
            var existing = _context.tbl_cart.FirstOrDefault(c => c.cust_id == req.custId && c.prod_id == req.prodId && c.cart_status == 0);
            if (existing != null) existing.Book_quantity += req.quantity > 0 ? req.quantity : 1;
            else
            {
                _context.tbl_cart.Add(new Cart
                {
                    cust_id = req.custId,
                    prod_id = req.prodId,
                    Book_quantity = req.quantity > 0 ? req.quantity : 1,
                    cart_status = 0
                });
            }
            _context.SaveChanges();
            return Ok(new { message = "added" });
        }

        [HttpPost("update")]
        public IActionResult Update([FromBody] UpdateReq req)
        {
            if (req == null || req.custId <= 0 || req.cartId <= 0) return BadRequest();
            var item = _context.tbl_cart.FirstOrDefault(c => c.cart_id == req.cartId && c.cust_id == req.custId && c.cart_status == 0);
            if (item == null) return NotFound();
            item.Book_quantity = req.quantity < 1 ? 1 : req.quantity;
            _context.SaveChanges();
            return Ok(new { message = "updated" });
        }

        [HttpPost("remove")]
        public IActionResult Remove([FromBody] RemoveReq req)
        {
            if (req == null || req.custId <= 0 || req.cartId <= 0) return BadRequest();
            var item = _context.tbl_cart.FirstOrDefault(c => c.cart_id == req.cartId && c.cust_id == req.custId && c.cart_status == 0);
            if (item == null) return NotFound();
            _context.tbl_cart.Remove(item);
            _context.SaveChanges();
            return Ok(new { message = "removed" });
        }
    }

    public class AddReq { public int custId { get; set; } public int prodId { get; set; } public int quantity { get; set; } = 1; }
    public class UpdateReq { public int custId { get; set; } public int cartId { get; set; } public int quantity { get; set; } }
    public class RemoveReq { public int custId { get; set; } public int cartId { get; set; } }
}
