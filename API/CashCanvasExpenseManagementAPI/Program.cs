using System.Text.Json.Serialization;
using AspNetCoreRateLimit;
using CashCanvas.Common.ServerCacheHandler;
using CashCanvas.WebApi.Extensions;
using CashCanvas.WebApi.Middlewares;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddConfigurationBindings(builder.Configuration);
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddRepositories();
builder.Services.AddServices();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddSwaggerDocumentation();
builder.Services.AddMemoryCache();
builder.Services.Configure<IpRateLimitOptions>(builder.Configuration.GetSection("IpRateLimiting"));
builder.Services.Configure<IpRateLimitPolicies>(builder.Configuration.GetSection("IpRateLimitPolicies"));
builder.Services.AddInMemoryRateLimiting();

builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();
builder.Services.AddSingleton<PasswordResetTokenBlacklist>();

// Add CORS policy
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularDev",
        policy => policy
            .WithOrigins("http://localhost:4200",
            "https://pl7l265h-4200.inc1.devtunnels.ms")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()  // only if you’re using cookies/auth
    );
});

WebApplication app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseCors("AllowAngularDev");
app.UseHttpsRedirection();
app.UseIpRateLimiting();
app.UseMiddleware<RequestResponseLoggingMiddleware>();
app.UseMiddleware<JWTMiddleware>();
app.UseMiddleware<SecurePayloadMiddleware>();
app.MapControllers();

app.Run();

// if want to use AesProtectionAttribute globally for all controllers:
// services.AddControllers(options =>
// {
//     options.Filters.Add<AesProtectionAttribute>();
// });