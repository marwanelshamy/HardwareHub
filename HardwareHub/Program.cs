using HardwareHub.Data;
using HardwareHub.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using HardwareHub.Data.Services;
using HardwareHub.Helpers;
using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.DataProtection;
var builder = WebApplication.CreateBuilder(args);

// On the server: if the settings file is missing or unfilled, show a setup checklist instead of crashing
var setupProblems = SetupCheck.Problems(builder);
if (setupProblems.Any(SetupCheck.IsBlocking))
{
    var setupApp = builder.Build();
    setupApp.Run(ctx =>
    {
        ctx.Response.StatusCode = 503;
        ctx.Response.ContentType = "text/html; charset=utf-8";
        return ctx.Response.WriteAsync(SetupCheck.Page(setupProblems));
    });
    setupApp.Run();
    return;
}

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("conString")));

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequiredLength = 8;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IEmailService, EmailService>();

builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Email"));
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddScoped<IAdminService, AdminService>();

// Keep the key ring on disk: shared IIS hosts may not load a user profile, and lost keys
// would sign everyone out and break every form after each app-pool restart.
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys")))
    .SetApplicationName("HardwareHub");

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/status/{0}");

app.UseHttpsRedirection();

// English formatting always; UI language English or Arabic (cookie, then browser header)
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("en", "en"),
    SupportedCultures = new List<CultureInfo> { new("en") },
    SupportedUICultures = new List<CultureInfo> { new("en"), new("ar") }
});

app.UseRouting();

app.UseAuthentication();   // must come before UseAuthorization
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Quick check for the live site: database reachable, parts loaded, email configured. No secrets.
app.MapGet("/health", async (AppDbContext db, Microsoft.Extensions.Options.IOptions<EmailSettings> mail) =>
{
    try
    {
        var parts = await db.Products.CountAsync();
        var orders = await db.Orders.CountAsync();
        return Results.Ok(new
        {
            status = "ok",
            database = "connected",
            parts,
            orders,
            email = string.IsNullOrWhiteSpace(mail.Value.SmtpPassword) ? "not configured" : "configured",
            environment = app.Environment.EnvironmentName
        });
    }
    catch (Exception ex)
    {
        return Results.Json(new { status = "error", database = "unreachable", error = ex.GetBaseException().Message }, statusCode: 503);
    }
});

try
{
    await AppDbInitializer.SeedAsync(app);
}
catch (Exception ex) when (!app.Environment.IsDevelopment())
{
    // Usually a wrong connection string or a database that isn't created yet: say so on the page
    app.Logger.LogCritical(ex, "Database setup failed at startup");
    var failed = WebApplication.CreateBuilder(args).Build();
    failed.Run(ctx =>
    {
        ctx.Response.StatusCode = 503;
        ctx.Response.ContentType = "text/html; charset=utf-8";
        return ctx.Response.WriteAsync(SetupCheck.Page(
            new[] { "The site could not connect to or set up the database. Check ConnectionStrings:conString (server, database name, user, password) against the MonsterASP database page." },
            ex.GetBaseException().Message));
    });
    failed.Run();
    return;
}

app.Run();