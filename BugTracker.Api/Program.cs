using System.Text.Json.Serialization;
using BugTracker.Api.Features.Auth;
using BugTracker.Api.Features.Comments;
using BugTracker.Api.Features.FixPlans;
using BugTracker.Api.Features.Memberships;
using BugTracker.Api.Features.Projects;
using BugTracker.Api.Features.Software;
using BugTracker.Api.Features.Tickets;
using BugTracker.Api.Features.Users;
using BugTracker.Domain.Memberships;
using BugTracker.Domain.Tickets;
using BugTracker.Domain.Users;
using BugTracker.Persistence.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<BugTrackerDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddOpenApi();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter<ProjectRole>(allowIntegerValues: false));
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter<TicketStatus>(allowIntegerValues: false));
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter<TicketPriority>(allowIntegerValues: false));
    });
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<CommentService>();
builder.Services.AddScoped<FixPlanService>();
builder.Services.AddScoped<MembershipService>();
builder.Services.AddScoped<ProjectService>();
builder.Services.AddScoped<SoftwareService>();
builder.Services.AddScoped<TicketService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<DefaultUserSeeder>();
builder.Services.Configure<DefaultUsersSeederOptions>(
    builder.Configuration.GetSection("DefaultUsersSeederOptions"));

builder.Services
    .AddIdentity<User, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<BugTrackerDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;

    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    if (app.Configuration.GetValue<bool>("Database:ApplyMigrations"))
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<BugTrackerDbContext>();
        await dbContext.Database.MigrateAsync();
    }

    var defaultUserSeeder = scope.ServiceProvider
        .GetRequiredService<DefaultUserSeeder>();

    await defaultUserSeeder.SeedAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapFallback("/api/{**path}", context => Results.NotFound().ExecuteAsync(context));
app.MapFallbackToFile("index.html");
app.Run();
