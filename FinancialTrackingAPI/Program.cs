using FinancialTrackingAPI;
using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models.Database;
using FinancialTrackingAPI.Options;
using FinancialTrackingAPI.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using Serilog;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Serilog replaces the default logging providers; it is configured from the "Serilog" section of appsettings.
builder.Services.AddSerilog((services, loggerConfiguration) => loggerConfiguration
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services));

// Add services to the container.
builder.Services.Configure<FinancialTrackingOptions>(builder.Configuration.GetSection("FinancialTracking"));

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

builder.Services.AddDbContext<FinancialTrackingContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("FinancialTracking")));
builder.Services.AddScoped<IFinancialTrackingContext>(sp => sp.GetRequiredService<FinancialTrackingContext>());
builder.Services.AddScoped<IAuthHandler, AuthHandler>();
builder.Services.AddScoped<IBudgetHandler, BudgetHandler>();
builder.Services.AddScoped<IExpenseHandler, ExpenseHandler>();
builder.Services.AddScoped<IHistoryHandler, HistoryHandler>();
builder.Services.AddScoped<IResourceHandler, ResourceHandler>();



builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;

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

// Require an authenticated user everywhere unless an endpoint is marked [AllowAnonymous].
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

const string FrontEndCorsPolicy = "FrontEnd";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontEndCorsPolicy, policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
{
    // The fallback policy applies to every endpoint not marked [AllowAnonymous], so document a 401 on each of them.
    options.AddOperationTransformer((operation, context, cancellationToken) =>
    {
        var allowsAnonymous = context.Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any();
        if (!allowsAnonymous)
        {
            operation.Responses ??= new OpenApiResponses();
            operation.Responses.TryAdd(
                StatusCodes.Status401Unauthorized.ToString(),
                new OpenApiResponse { Description = "Not logged in, or the auth cookie has expired" });
        }

        return Task.CompletedTask;
    });
});

var app = builder.Build();

// Creates the database file if it doesn't exist, and applies any pending migrations.
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<FinancialTrackingContext>().Database.Migrate();

// First in the pipeline so it sees every response, including 401s from auth and unhandled exceptions.
app.UseMiddleware<RequestLoggingMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}


app.UseHttpsRedirection();

app.UseCors(FrontEndCorsPolicy);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
