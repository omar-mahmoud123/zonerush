using Microsoft.AspNetCore.Authentication.Cookies;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<Db>();

// Who is signed in is kept in an encrypted cookie (role + user id), spec 3.1c/d.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Login";
        o.AccessDeniedPath = "/Login";
        o.Cookie.Name = "ZoneRush.Auth";
        o.SlidingExpiration = true;
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

builder.Services.AddAuthorization(o =>
{
    o.AddPolicy(Roles.Admin, p => p.RequireRole(Roles.Admin));
    o.AddPolicy(Roles.Partner, p => p.RequireRole(Roles.Partner));
    o.AddPolicy(Roles.Rider, p => p.RequireRole(Roles.Rider));
    o.AddPolicy(Roles.Customer, p => p.RequireRole(Roles.Customer));
    o.AddPolicy("super", p => p.RequireRole(Roles.Admin).RequireClaim(Claims.AdminRole, "Super Admin"));
});

// Pages of a user type open only for a signed-in user of that type.
builder.Services.AddRazorPages(o =>
    {
        o.Conventions.AuthorizeFolder("/Admin", Roles.Admin);
        o.Conventions.AuthorizePage("/Admin/Admins", "super");
        o.Conventions.AuthorizeFolder("/Partner", Roles.Partner);
        o.Conventions.AuthorizeFolder("/Rider", Roles.Rider);
        o.Conventions.AuthorizeFolder("/Customer", Roles.Customer);
    })
    .AddMvcOptions(o => o.Filters.Add<DbErrorFilter>());

var app = builder.Build();

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Error");

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Signed-in pages are never cached, so "Back" after Log out does not show private data.
app.Use(async (ctx, next) =>
{
    if (ctx.User.Identity?.IsAuthenticated == true)
        ctx.Response.Headers.CacheControl = "no-store";
    await next();
});

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
