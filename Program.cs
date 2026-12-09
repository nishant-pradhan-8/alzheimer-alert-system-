using alzheimer_alert_system.Data;
using alzheimer_alert_system.Helpers;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.Repositories;
using alzheimer_alert_system.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

DotEnv.Load(Path.Combine(Directory.GetCurrentDirectory(), ".env"));

var builder = WebApplication.CreateBuilder(args);

NepalLocationCatalog.Load(Path.Combine(builder.Environment.WebRootPath, "data", "nepal-hierarchy.json"));

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

// shortcut: fixed to RDS MySQL 8.0.x; bump when changing RDS engine version
var serverVersion = new MySqlServerVersion(new Version(8, 0, 39));
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(connectionString, serverVersion));

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
});

builder.Services.AddScoped<IAccountService, AccountService>();
var photoServiceBaseUrl = builder.Configuration["PhotoService:BaseUrl"];
if (!string.IsNullOrWhiteSpace(photoServiceBaseUrl))
{
    builder.Services.AddHttpClient<IFileStorage, PhotoServiceFileStorage>(client =>
    {
        client.BaseAddress = new Uri(photoServiceBaseUrl.TrimEnd('/') + "/");
        var apiKey = builder.Configuration["PhotoService:ApiKey"];
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            client.DefaultRequestHeaders.Add("x-api-key", apiKey);
        }
    });
}
else
{
    builder.Services.AddScoped<IFileStorage, LocalFileStorage>();
}

var alertServiceBaseUrl = builder.Configuration["AlertService:BaseUrl"];
if (!string.IsNullOrWhiteSpace(alertServiceBaseUrl))
{
    builder.Services.AddHttpClient<IAlertNotifier, AlertServiceHttpClient>(client =>
    {
        client.BaseAddress = new Uri(alertServiceBaseUrl.TrimEnd('/') + "/");
        var apiKey = builder.Configuration["AlertService:ApiKey"];
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            client.DefaultRequestHeaders.Add("x-api-key", apiKey);
        }
    });
}
else
{
    builder.Services.AddScoped<IAlertNotifier, NoOpAlertNotifier>();
}

var sightingServiceBaseUrl = builder.Configuration["SightingService:BaseUrl"];
if (!string.IsNullOrWhiteSpace(sightingServiceBaseUrl))
{
    builder.Services.AddHttpClient<ISightingSubmitter, SightingServiceHttpClient>(client =>
    {
        client.BaseAddress = new Uri(sightingServiceBaseUrl.TrimEnd('/') + "/");
        var apiKey = builder.Configuration["SightingService:ApiKey"];
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            client.DefaultRequestHeaders.Add("x-api-key", apiKey);
        }
    });
}
else
{
    builder.Services.AddScoped<ISightingSubmitter, LocalSightingSubmitter>();
}

builder.Services.AddScoped<IPatientRepository, PatientRepository>();
builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<ICaseRepository, CaseRepository>();
builder.Services.AddScoped<IAlertRepository, AlertRepository>();
builder.Services.AddScoped<IAlertService, AlertService>();
builder.Services.AddScoped<ICaseService, CaseService>();
builder.Services.AddScoped<IAuthorityService, AuthorityService>();
builder.Services.AddScoped<IUserAdminService, UserAdminService>();
builder.Services.AddScoped<IArticleRepository, ArticleRepository>();
builder.Services.AddScoped<IArticleService, ArticleService>();
builder.Services.AddScoped<IFoundReportRepository, FoundReportRepository>();
builder.Services.AddScoped<IPublicService, PublicService>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");
app.UseHttpsRedirection();

// MapStaticAssets only serves build-time files; runtime uploads need StaticFiles.
var uploadsPath = Path.Combine(app.Environment.WebRootPath, "uploads");
Directory.CreateDirectory(uploadsPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsPath),
    RequestPath = "/uploads"
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
    await DbInitializer.SeedAsync(app.Services, app.Configuration, logger);
}

app.Run();
