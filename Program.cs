using DotNetEnv;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using TechZone.Infrastructure.Persistence;
using TechZone.Infrastructure;
using TechZone.Middleware;
var builder = WebApplication.CreateBuilder(args);

var envFilePath = Path.Combine(builder.Environment.ContentRootPath, ".env");
if (File.Exists(envFilePath))
{
    Env.Load(envFilePath, new LoadOptions(setEnvVars: true, clobberExistingVars: false, onlyExactPath: true));
}

var cloudflareFromEnvironment = new Dictionary<string, string?>
{
    ["CloudflareAi:Enabled"] = Environment.GetEnvironmentVariable("CLOUDFLARE_AI_ENABLED"),
    ["CloudflareAi:AccountId"] = Environment.GetEnvironmentVariable("CLOUDFLARE_ACCOUNT_ID"),
    ["CloudflareAi:ApiToken"] = Environment.GetEnvironmentVariable("CLOUDFLARE_API_TOKEN"),
    ["CloudflareAi:Model"] = Environment.GetEnvironmentVariable("CLOUDFLARE_AI_MODEL"),
    ["CloudflareAi:BaseUrl"] = Environment.GetEnvironmentVariable("CLOUDFLARE_AI_BASE_URL")
}
.Where(setting => !string.IsNullOrWhiteSpace(setting.Value))
.ToDictionary(setting => setting.Key, setting => setting.Value);

builder.Configuration.AddInMemoryCollection(cloudflareFromEnvironment);
builder.Configuration.AddEnvironmentVariables();

builder.Services
    .AddOptions<CloudflareAiOptions>()
    .Bind(builder.Configuration.GetSection(CloudflareAiOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<CloudflareAiOptions>, CloudflareAiOptionsValidator>();
builder.Services.AddHttpClient<ICloudflareAiClient, CloudflareAiClient>();
builder.Services
    .AddOptions<TechZoneMagicOptions>()
    .Bind(builder.Configuration.GetSection(TechZoneMagicOptions.SectionName));

builder.Services.AddControllersWithViews();
builder.Services.Configure<RazorViewEngineOptions>(options =>
{
    options.ViewLocationExpanders.Add(new FeatureViewLocationExpander());
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 64 * 1024 * 1024;
});
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 64 * 1024 * 1024;
});
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<FrenchIdentityErrorDescriber>()
    .AddDefaultTokenProviders();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IFavoriteService, FavoriteService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IHomeMediaService, HomeMediaService>();
builder.Services.AddScoped<INewsletterService, NewsletterService>();
builder.Services.AddScoped<IVisitorService, VisitorService>();
builder.Services.AddScoped<INeedInterpreter, NeedInterpreter>();
builder.Services.AddScoped<IProductSelector, ProductSelector>();
builder.Services.AddScoped<IRecommendationAssembler, RecommendationAssembler>();
builder.Services.AddScoped<ITechZoneMagicService, TechZoneMagicService>();
builder.Services.AddScoped<IMagicSessionContextStore, MagicSessionContextStore>();

var app = builder.Build();

var cloudflareAiOptions = app.Services.GetRequiredService<IOptions<CloudflareAiOptions>>().Value;
app.Logger.LogInformation(
    "Cloudflare Workers AI: Enabled={Enabled}, AccountIdConfigured={AccountIdConfigured}, ApiTokenConfigured={ApiTokenConfigured}, Model={Model}, BaseUrl={BaseUrl}",
    cloudflareAiOptions.Enabled,
    !string.IsNullOrWhiteSpace(cloudflareAiOptions.AccountId),
    !string.IsNullOrWhiteSpace(cloudflareAiOptions.ApiToken),
    string.IsNullOrWhiteSpace(cloudflareAiOptions.Model) ? "(non renseigné)" : cloudflareAiOptions.Model,
    cloudflareAiOptions.BaseUrl);

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    await DbSeeder.SeedAsync(dbContext, userManager, roleManager);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

var uploadsPath = Path.Combine(app.Environment.WebRootPath, "uploads");
Directory.CreateDirectory(uploadsPath);

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsPath),
    RequestPath = "/uploads"
});

app.UseRouting();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<VisitorTrackingMiddleware>();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
