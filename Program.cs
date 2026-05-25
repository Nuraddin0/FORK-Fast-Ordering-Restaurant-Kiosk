using FORK.Repositories;
using FORK.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Authentication.Cookies;
using System;
using System.Collections.Generic;
using System.Globalization;
using Serilog;

// Bootstrap early logger
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("Logs/log-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Swap default logger
    builder.Host.UseSerilog();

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

    builder.Services.AddScoped<IMenuItemRepository, MenuItemRepository>();
    builder.Services.AddScoped<IOrderRepository, OrderRepository>();

    // ML Recommendation Service HTTP Configuration
    builder.Services.AddHttpClient<IMLRecommendationService, MLRecommendationService>(client =>
    {
        client.BaseAddress = new Uri("http://localhost:8000");
    });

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

    // SignalR Mapping Needs Configuration
    builder.Services.AddSignalR();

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

    // Request Logging
    app.UseSerilogRequestLogging();

    app.MapHub<FORK.Hubs.OrderHub>("/orderHub");

    app.UseSession();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapRazorPages();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }