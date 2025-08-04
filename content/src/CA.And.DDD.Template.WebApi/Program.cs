using CA.And.DDD.Template.Infrastructure.Installers;
using CA.And.DDD.Template.Infrastructure.Persistance.MsSql;
using Scalar.AspNetCore;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.InstallEntityFramework();
builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.InstallSwagger();
builder.InstallApplicationSettings();

var redisConnection = builder.InstallRedis();
builder.InstallRedisCache();

builder.Services.AddSingleton<IConnectionMultiplexer>(redisConnection);

builder.InstallTelemetry(builder.Configuration, redisConnection);
builder.InstallMassTransit();
builder.InstallDependencyInjectionRegistrations();
builder.Services.AddOpenApi();
var app = builder.Build();


using (var scope = app.Services.CreateScope())
{
    var appDbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    EntityFrameworkInstaller.SeedDatabase(appDbContext);
};


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}


app.UseHttpsRedirection();

// Add metrics middleware to track all requests
app.UseMetricsMiddleware();

//app.UseAuthorization();

app.MapControllers();

// Add health check endpoints
app.UseHealthCheckEndpoints();

app.UseExceptionHandler();

app.Run();
