using DinkToPdf;
using DinkToPdf.Contracts;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Filters;
using Thrift_Society_Management_PVR_LTD_2026.Helpers;
using Thrift_Society_Management_PVR_LTD_2026.Interfaces;
using Thrift_Society_Management_PVR_LTD_2026.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{   
    options.Filters.Add(new AuthorizeFilter());    
    options.Filters.Add(new NoCacheAttribute());
    options.Filters.Add<NotificationFilter>();
});

builder.Services.AddHttpContextAccessor();

var dllName = Environment.Is64BitProcess ? "libwkhtmltox.dll" : "libwkhtmltox_32.dll";
var wkhtmlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DinkToPdfLib", dllName);
CustomAssemblyLoadContext loadContext = new CustomAssemblyLoadContext();
loadContext.LoadUnmanagedLibrary(wkhtmlPath);

builder.Services.AddSingleton<IConverter>(new SynchronizedConverter(new PdfTools()));
builder.Services.AddSingleton<ViewRenderService>();

builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<FDService>();
builder.Services.AddScoped<AllServiceClass>();
builder.Services.AddScoped<NotificationFilter>();
builder.Services.AddScoped<NotificationHelper>();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = "MyCookieAuth";
    options.DefaultChallengeScheme = "MyCookieAuth";
    options.DefaultSignInScheme = "MyCookieAuth";
})
.AddCookie("MyCookieAuth", options =>
{
    options.LoginPath = "/Admins/AdminLogin";
    options.LogoutPath = "/Admins/Logout";
    options.AccessDeniedPath = "/Admins/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

builder.Services.AddAuthorization();
builder.WebHost.UseUrls("http://localhost:7083");
var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();


app.Use(async (context, next) =>
{
    context.Response.OnStarting(state =>
    {
        var httpContext = (HttpContext)state!;

        var ct = httpContext.Response.ContentType ?? string.Empty;

        if (ct.Contains("text/html", StringComparison.OrdinalIgnoreCase))
        {
            if (!httpContext.Response.HasStarted)
            {
                httpContext.Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
                httpContext.Response.Headers["Pragma"] = "no-cache";
                httpContext.Response.Headers["Expires"] = "0";
            }
        }

        return Task.CompletedTask;

    }, context);

    await next();
});

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Admins}/{action=AdminLogin}/{id?}");

app.Run();