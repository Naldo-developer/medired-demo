using System.Globalization;
using MediRed.Data;
using MediRed.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
// Console logs work without administrator access to the Windows Event Log.
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "App_Data"));
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys")))
    .SetApplicationName("MediRed.Local");
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(builder.Configuration.GetConnectionString("MediRed")));
builder.Services.AddScoped<PasswordHasher<AppUser>>();
builder.Services.AddScoped<RecordAccessService>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "MediRed.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.LoginPath = "/Login";
    options.AccessDeniedPath = "/AccesoDenegado";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
});
builder.Services.AddAuthorization();
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/");
    options.Conventions.AllowAnonymousToPage("/Login");
    options.Conventions.AllowAnonymousToPage("/Error");
    options.Conventions.AllowAnonymousToPage("/AccesoDenegado");
    options.Conventions.AuthorizeFolder("/Paciente", "Paciente");
    options.Conventions.AuthorizeFolder("/Doctor", "Doctor");
});
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Paciente", policy => policy.RequireRole("Paciente"))
    .AddPolicy("Doctor", policy => policy.RequireRole("Doctor"));

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    if (args.Contains("--reset-demo"))
    {
        await DemoData.ResetAsync(db, scope.ServiceProvider.GetRequiredService<PasswordHasher<AppUser>>());
        Console.WriteLine("Escenario inicial restaurado: registros de Lucía privados; sin actividad; autorización de Mateo disponible para Camila.");
        return;
    }
    await DemoData.SeedAsync(db, scope.ServiceProvider.GetRequiredService<PasswordHasher<AppUser>>());
}

app.UseExceptionHandler("/Error");
app.UseRequestLocalization(new RequestLocalizationOptions()
    .SetDefaultCulture("es-PE").AddSupportedCultures("es-PE").AddSupportedUICultures("es-PE"));
app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "same-origin";
    context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; style-src 'self'; img-src 'self' data:; script-src 'self'; font-src 'self'; form-action 'self'; frame-ancestors 'none'; base-uri 'self'";
    await next();
});
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.Run();

public partial class Program { }
