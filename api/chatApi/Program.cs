using chatApi.Data;
using chatApi.Hubs;
using chatApi.Service;
using chatApi.Service.AdminServices;
using chatApi.Service.AdminServices.Backgrounds;
using chatApi.Service.AdminServices.Complaints;
using chatApi.Service.AdminServices.Dashboard;
using chatApi.Service.AdminServices.Users;
using chatApi.Service.UserServices;
using chatApi.Token;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Context;
using Serilog.Events;
using Serilog.Formatting.Json;
using System.Text;
using System.IO;
using chatApi.Service.AdminServices.Log;

var logDirectory = Path.Combine(Directory.GetCurrentDirectory(), "Logs");
if (!Directory.Exists(logDirectory))
    Directory.CreateDirectory(logDirectory);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.File(
        formatter: new JsonFormatter(),
        path: Path.Combine(logDirectory, "logs.json"),
        rollingInterval: RollingInterval.Day)
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();

builder.Services.AddSignalR();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("account", ctx => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new()
        {
            PermitLimit = 15, Window = TimeSpan.FromMinutes(1)
        }));
});

builder.Services.AddScoped<IService, AccountService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAdminAccessValidator, AdminAccessValidator>();
builder.Services.AddScoped<IAdminDashboard, AdminDashBoard>();
builder.Services.AddScoped<IAdminComplaints, AdminComplaints>();
builder.Services.AddScoped<IAdminUsers, AdminUsers>();
builder.Services.AddScoped<IAdminBackgrounds, AdminBackgrounds>();
builder.Services.AddScoped<IAdminLogs, AdminLogs>();

builder.Services.AddDbContext<ChatDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ChatApiDb"))
);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policyBuilder =>
    {
        policyBuilder.WithOrigins(

            "https://localhost:5173",
            "http://localhost:5173")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

var jwtSettingsSection = builder.Configuration.GetSection("JwtSettings");
builder.Services.Configure<JwtSettings>(jwtSettingsSection);
var jwtSettings = jwtSettingsSection.Get<JwtSettings>();
if (jwtSettings == null || Encoding.UTF8.GetByteCount(jwtSettings.Key) < 32 || jwtSettings.ExpiresInMinutes <= 0)
    throw new InvalidOperationException("Set JwtSettings__Key to a random secret of at least 32 bytes.");
if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("ChatApiDb")))
    throw new InvalidOperationException("Set ConnectionStrings__ChatApiDb.");
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = key
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;

                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/chatHub"))
                {
                    context.Token = accessToken;
                }
                else
                {
                    var cookieToken = context.Request.Cookies["token"];
                    if (!string.IsNullOrEmpty(cookieToken))
                    {
                        context.Token = cookieToken;
                    }
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddControllers()
    .AddNewtonsoftJson(options =>
    {
        options.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.Use(async (context, next) =>
{
    var user = context.User.Identity?.Name ?? "system";
    var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    using (LogContext.PushProperty("User", user))
    using (LogContext.PushProperty("IP", ip))
    {
        await next.Invoke();
    }
});

app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();
app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.Use(async (ctx, next) =>
{
    if (ctx.User.Identity?.IsAuthenticated == true)
    {
        var id = ctx.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var role = ctx.User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        var user = int.TryParse(id, out var uid)
            ? await ctx.RequestServices.GetRequiredService<ChatDbContext>().Users.FindAsync(uid) : null;
        if (user == null || user.IsSuspended || user.Role.ToString() != role)
        {
            ctx.Response.StatusCode = 403;
            return;
        }
    }
    await next();
});

app.MapHub<ChatHub>("/chatHub");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "ChatApi v1");
    });
}

app.MapControllers();
app.Run();
