using KurtBorgEnterpriseHome.Models;
using KurtBorgEnterpriseHome.Repositories;
using KurtBorgEnterpriseHome.Filters;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add Memory Cache
builder.Services.AddMemoryCache();

// Add Session
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Add Authentication
builder.Services.AddAuthentication("CookieAuth")
    .AddCookie("CookieAuth", options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
    });

// Add DbContext with SQLite Database (for persistent storage)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite("Data Source=catalog.db"));

// Register repositories as keyed services
builder.Services.AddKeyedScoped<IItemsRepository, ItemsInMemoryRepository>("InMemory");
builder.Services.AddKeyedScoped<IItemsRepository, ItemsDbRepository>("Database");

// Register filters
builder.Services.AddScoped<ValidatorAuthorizationFilter>();

var app = builder.Build();

// Seed the database with initial data
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    
    // Apply any pending migrations (or create database if it doesn't exist)
    context.Database.Migrate();
    
    // Check if admin user exists, if not create it
    if (!context.Users.Any(u => u.Email == "admin@site.com"))
    {
        context.Users.Add(new User
        {
            Email = "admin@site.com",
            Password = "admin123",
            Name = "Site Administrator",
            Role = "SiteAdmin"
        });
        context.SaveChanges();
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();