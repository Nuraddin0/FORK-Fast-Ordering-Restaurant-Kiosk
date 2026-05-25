using FORK.Repositories;
using FORK.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Authentication.Cookies;
using System;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// Razor Pages servislerini sisteme ekliyoruz
builder.Services.AddRazorPages();

// Session Setup
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddScoped<MenuItemRepository>();
builder.Services.AddScoped<OrderRepository>();
builder.Services.AddScoped<IMLRecommendationService, MockMLRecommendationService>();

// Cookie Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options => 
    {
        options.LogoutPath = "/Manager/Logout";
        options.AccessDeniedPath = "/Manager/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(2);

        options.Events = new Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationEvents
        {
            OnRedirectToLogin = context =>
            {
                if (context.Request.Path.StartsWithSegments("/KDS") && !context.Request.Path.StartsWithSegments("/KDS/Login"))
                {
                    context.Response.Redirect("/KDS/Login");
                }
                else
                {
                    context.Response.Redirect("/Manager/Login");
                }
                return System.Threading.Tasks.Task.CompletedTask;
            }
        };
    });

var app = builder.Build();


// Custom culture for currency formatting (using Turkish Lira symbol)
var customCulture = (CultureInfo)new CultureInfo("en-US").Clone();
customCulture.NumberFormat.CurrencySymbol = "₺";

var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(customCulture),
    SupportedCultures = new List<CultureInfo> { customCulture },
    SupportedUICultures = new List<CultureInfo> { customCulture }
};
app.UseRequestLocalization(localizationOptions);


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

app.Run();