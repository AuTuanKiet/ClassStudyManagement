using ClassStudyManagement.Data;
using ClassStudyManagement.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add User Secrets trong Development
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets<Program>();
}

// Services configuration...
builder.Services.AddControllersWithViews();

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Session
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(120);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Thêm memory cache
builder.Services.AddMemoryCache();

// Đăng ký các service dependencies
builder.Services.AddScoped<OpenAIService>();
builder.Services.AddScoped<MockAIService>();

// Tạo HybridAIService
builder.Services.AddScoped<HybridAIService>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var logger = sp.GetRequiredService<ILogger<HybridAIService>>();
    return new HybridAIService(configuration, logger);
});

// Wrap HybridAIService với MonitoredAIService
builder.Services.AddScoped<IAIService>(sp =>
{
    var hybridService = sp.GetRequiredService<HybridAIService>();
    return new MonitoredAIService(hybridService);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
