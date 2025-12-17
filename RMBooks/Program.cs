using Microsoft.EntityFrameworkCore;
using RMBooks.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllersWithViews();

// Add DbContext
builder.Services.AddDbContext<myContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("myconnection")));

// Add Session
builder.Services.AddSession();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var ctx = scope.ServiceProvider.GetRequiredService<myContext>();
    ctx.Database.Migrate();
    if (!ctx.Admins.Any())
    {
        ctx.Admins.Add(new Admin
        {
            admin_name = "Admin",
            admin_email = "admin@example.com",
            admin_password = "admin123",
            admin_image = "default.png"
        });
    }
    if (!ctx.tbl_Category.Any())
    {
        ctx.tbl_Category.Add(new Category { category_name = "General" });
    }
    ctx.SaveChanges();
    if (!ctx.tbl_book.Any())
    {
        var catId = ctx.tbl_Category.Select(c => c.category_id).First();
        ctx.tbl_book.Add(new Book
        {
            book_name = "Sample Book",
            book_price = "500",
            book_description = "Initial sample book",
            book_image = "default.png",
            cat_id = catId
        });
        ctx.SaveChanges();
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

// Use Session Middleware
app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Customer}/{action=Index}/{id?}");

app.Run();
