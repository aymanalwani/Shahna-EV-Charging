using ChargingStation.Helpers;
using ChargingStation.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Every POST must carry an antiforgery token (CSRF protection)
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()));

builder.Services.AddDistributedMemoryCache();

builder.Services.AddDbContext<ChargingStationContext>(option =>
option.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSession(option =>
{
    option.IdleTimeout = TimeSpan.FromMinutes(60);
    option.Cookie.HttpOnly = true;                 // JavaScript can't read the session cookie
    option.Cookie.SameSite = SameSiteMode.Lax;     // Other sites' requests don't carry the cookie
    // In production the cookie is HTTPS-only. In development HTTP is allowed
    // so the http profile (localhost:5019) keeps working
    option.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

builder.Services.AddScoped<EmailHelper>();

// Rate limit: 5 requests per 5 minutes per IP and page (login, forgot password, OTP)
// shortcut: in-memory and per IP; move to a shared store behind multiple servers or a proxy
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("auth", http => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        // Keyed by endpoint, not URL text: /account/login and /Account/Login/ are the same page
        // and used to get separate counters, so the limit could be bypassed by changing the URL's case
        $"{http.Connection.RemoteIpAddress}|{http.GetEndpoint()?.DisplayName ?? http.Request.Path.Value?.ToLowerInvariant()}",
        _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(5),
            QueueLimit = 0
        }));
    options.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        ctx.HttpContext.Response.ContentType = "text/html; charset=utf-8";
        await ctx.HttpContext.Response.WriteAsync(
            "<div dir='rtl' style='font-family:sans-serif;max-width:480px;margin:80px auto;text-align:center'>" +
            "<h2>محاولات كثيرة</h2><p>تجاوزت عدد المحاولات المسموح (5). حاول مرة ثانية بعد 5 دقائق.</p>" +
            "<a href='/Account/Login'>الرجوع لتسجيل الدخول</a></div>", ct);
    };
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Security headers on every response
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Frame-Options"] = "DENY";                         // No framing (clickjacking)
    h["X-Content-Type-Options"] = "nosniff";               // No MIME sniffing
    h["Referrer-Policy"] = "strict-origin-when-cross-origin"; // Don't leak internal URLs to other sites
    await next();
});

app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();
app.UseSession();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}")
    .WithStaticAssets();

app.Run();

