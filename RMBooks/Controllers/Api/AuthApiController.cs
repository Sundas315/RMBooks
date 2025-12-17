using Microsoft.AspNetCore.Mvc;
using RMBooks.Models;
using System.Linq;

namespace RMBooks.Controllers.Api
{
    [ApiController]
    [Route("api/auth")]
    public class AuthApiController : ControllerBase
    {
        private readonly myContext _context;
        public AuthApiController(myContext context) { _context = context; }

        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginReq req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.email) || string.IsNullOrWhiteSpace(req.password))
                return BadRequest(new { message = "Email and password required" });

            var admin = _context.Admins.FirstOrDefault(a => a.admin_email == req.email && a.admin_password == req.password);
            if (admin != null)
            {
                return Ok(new { role = "admin", id = admin.admin_id, name = admin.admin_name });
            }

            var cust = _context.tbl_Customer.FirstOrDefault(c => c.customer_email == req.email && c.customer_password == req.password);
            if (cust != null)
            {
                return Ok(new { role = "customer", id = cust.customer_id, name = cust.customer_name });
            }

            return Unauthorized(new { message = "Invalid credentials" });
        }
    }

    public class LoginReq
    {
        public string email { get; set; }
        public string password { get; set; }
    }
}
