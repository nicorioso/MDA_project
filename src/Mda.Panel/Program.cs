using Mda.Core;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    WebRootPath = Path.Combine(AppContext.BaseDirectory, "wwwroot")
});
builder.Services.AddDbContext<StoryDb>(options => options.UseNpgsql(
    builder.Configuration.GetConnectionString("Mda") ?? throw new InvalidOperationException("Configura ConnectionStrings__Mda.")));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath = "/Login";
    options.Cookie.Name = "Mda.Editor";
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
});
builder.Services.AddAuthorization(options => options.AddPolicy("Editor", policy => policy.RequireRole("Editor")));
builder.Services.AddRazorPages(options => options.Conventions.AuthorizePage("/Index", "Editor"));

var app = builder.Build();
app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    await next();
});
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.Run();
