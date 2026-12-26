using AccountingSystem.Data;
using AccountingSystem.Services;
using AccountingSystem.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddHttpContextAccessor();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("PasswordRecovery", context =>
        RateLimitPartition.GetSlidingWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(15),
                SegmentsPerWindow = 15
            }));
});

var connectionString = new SqliteConnectionStringBuilder
{
    DataSource = "AccountingSystemDatabase.db",
    Mode = SqliteOpenMode.ReadWriteCreate,
    Password = "AccountingSystem@123#123.Ahmad@Rohani"
};

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString.ConnectionString)
    .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));

builder.Services.AddIdentity<User, Role>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<Role>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.ConfigureApplicationCookie(p =>
{
    p.LoginPath = "/Auth";
    p.LogoutPath = "/Auth/Logout";
}
);

builder.Services.AddScoped<RecoveryCodeService>();
builder.Services.AddSingleton(connectionString);
builder.Services.AddSingleton<DataBackupGate>();
builder.Services.AddSingleton<ApplicationBackupService>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var tableCount = await context.Database.SqlQueryRaw<int>(
        "SELECT COUNT(*) AS Value FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'").SingleAsync();
    if (tableCount == 0 || (await context.Database.GetAppliedMigrationsAsync()).Any())
    {
        await context.Database.MigrateAsync();
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.Use((context, next) => app.Services.GetRequiredService<DataBackupGate>().InvokeAsync(context, next));
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/Journal", out var file) && file.HasValue &&
        !SystemRoles.CanAccessShares(context.User))
    {
        var name = file.Value.TrimStart('/');
        var database = context.RequestServices.GetRequiredService<ApplicationDbContext>();
        if (context.User.Identity?.IsAuthenticated != true ||
            !await database.JournalEntries.AnyAsync(entry => entry.ChequePhoto == name, context.RequestAborted))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
    }
    await next(context);
});
app.UseWhen(context => context.Request.Path.StartsWithSegments("/Items") ||
    context.Request.Path.StartsWithSegments("/Profiles") || context.Request.Path.StartsWithSegments("/Journal"),
    branch => branch.UseStaticFiles());

app.MapStaticAssets().AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
