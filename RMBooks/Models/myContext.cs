using Microsoft.EntityFrameworkCore;

namespace RMBooks.Models
{
    public class myContext : DbContext
    {
        public myContext(DbContextOptions<myContext> options) : base(options)
        {

        }
        public DbSet<Admin> Admins { get; set; }
        public DbSet<Customer> tbl_Customer { get; set; }
        public DbSet<Book> tbl_book { get; set; }
        public DbSet<Category> tbl_Category { get; set; }
        public DbSet<Cart> tbl_cart { get; set; }
        public DbSet<Feedback> tbl_feedback { get; set; }
        public DbSet<Faqs> tbl_faqs { get; set; }
        public DbSet<Order> tbl_order { get; set; }
        public DbSet<OrderItem> tbl_orderitems { get; set; }
    }
}
