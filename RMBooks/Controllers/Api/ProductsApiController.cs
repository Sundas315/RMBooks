using Microsoft.AspNetCore.Mvc;
using RMBooks.Models;
using System.Linq;
using System;

namespace RMBooks.Controllers.Api
{
    [ApiController]
    [Route("api/products")]
    public class ProductsApiController : ControllerBase
    {
        private readonly myContext _context;
        public ProductsApiController(myContext context) { _context = context; }

        [HttpGet]
        public IActionResult List([FromQuery] string q, [FromQuery] int? category, [FromQuery] decimal? minPrice, [FromQuery] decimal? maxPrice, [FromQuery] int page = 1, [FromQuery] int pageSize = 12)
        {
            var query = _context.tbl_book.AsQueryable();
            if (!string.IsNullOrWhiteSpace(q)) query = query.Where(b => b.book_name.Contains(q));
            if (category.HasValue && category.Value > 0) query = query.Where(b => b.cat_id == category.Value);

            var joined = query.Join(_context.tbl_Category, b => b.cat_id, c => c.category_id, (b, c) => new
            {
                id = b.book_id,
                name = b.book_name,
                price = b.book_price,
                image = b.book_image,
                categoryId = c.category_id,
                category = c.category_name
            }).ToList();

            if (minPrice.HasValue || maxPrice.HasValue)
            {
                joined = joined.Where(x =>
                {
                    decimal price;
                    if (!decimal.TryParse(x.price, out price)) price = 0m;
                    bool okMin = !minPrice.HasValue || price >= minPrice.Value;
                    bool okMax = !maxPrice.HasValue || price <= maxPrice.Value;
                    return okMin && okMax;
                }).ToList();
            }

            int total = joined.Count;
            int pages = (int)Math.Ceiling(total / (double)pageSize);
            if (page < 1) page = 1;
            if (page > pages && pages > 0) page = pages;
            var data = joined.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            return Ok(new { total, page, pages, data });
        }

        [HttpGet("{id:int}")]
        public IActionResult Get(int id)
        {
            var book = _context.tbl_book.FirstOrDefault(b => b.book_id == id);
            if (book == null) return NotFound();
            var category = _context.tbl_Category.FirstOrDefault(c => c.category_id == book.cat_id);
            return Ok(new
            {
                id = book.book_id,
                name = book.book_name,
                price = book.book_price,
                description = book.book_description,
                image = book.book_image,
                categoryId = book.cat_id,
                category = category?.category_name
            });
        }
    }
}
