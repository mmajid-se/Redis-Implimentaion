using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Redis_Implimentaion.Redis.Intercepter;
using Redis_Implimentaion.Redis;
using StackExchange.Redis;
using System;
using Redis_Implimentaion.Data;
using Redis_Implimentaion.Models;
using static Redis_Implimentaion.Models.ProjectCacheProvider;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddDbContext<EmployeeContext>((serviceProvider, options) =>
{
    options.UseInMemoryDatabase("TestDb");

    // Resolve the interceptor from DI
    var interceptor = serviceProvider.GetRequiredService<SaveChangesInterceptor>();
    options.AddInterceptors(interceptor);
});

// Add Redis cache service + interceptor
builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect("localhost:6379,password=MyStrongPassword123"));


builder.Services.AddSingleton<ICachableProvider, ProjectCacheProvider>();
builder.Services.AddSingleton<ICachableProvider, StudentCacheProvider>();


builder.Services.AddScoped<IRedisCacheService>(sp =>
{
    var multiplexer = sp.GetRequiredService<IConnectionMultiplexer>();
    var db = multiplexer.GetDatabase();
    var config = sp.GetRequiredService<IConfiguration>();
    return new RedisCacheService(db, config);
});


builder.Services.AddScoped<SaveChangesInterceptor, RedisSyncInterceptor>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();


builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    options.JsonSerializerOptions.WriteIndented = true;
});
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EmployeeContext>();
    db.Database.EnsureCreated(); 
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
