using Microsoft.EntityFrameworkCore;
using VyshMarket.Payments.Data;
using VyshMarket.Payments.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<PaymentsDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("PaymentsDatabase")));

builder.Services.AddScoped<PaymentsService>();
builder.Services.AddScoped<PaymentProcessor>();
builder.Services.AddHostedService<PaymentConsumer>();
builder.Services.AddHostedService<PaymentOutboxPublisher>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
    await db.Database.MigrateAsync();
}

app.MapOpenApi();

app.UseSwaggerUI(options =>
    options.SwaggerEndpoint("/openapi/v1.json", "Payments API"));

app.MapControllers();

app.Run();
