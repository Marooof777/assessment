using System.Text.Json.Serialization;
using Claims.Api.Data;
using Claims.Api.Endpoints;
using Claims.Api.Messaging;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<ClaimsDb>(o => o.UseSqlite(builder.Configuration.GetConnectionString("Claims") ?? "Data Source=claims.db"));
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins("http://localhost:4200").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddHostedService<OutboxPublisher>();
builder.Services.AddHostedService<NotificationConsumer>();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ClaimsDb>();
    db.Database.EnsureCreated();
    Seed.Run(db);
}

app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();
app.Use(async (ctx, next) =>
{
    try { await next(); }
    catch (UnauthorizedAccessException ex) { ctx.Response.StatusCode = 401; await ctx.Response.WriteAsJsonAsync(new { error = ex.Message }); }
});
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapClaims();
app.MapDashboard();
app.Run();

public partial class Program;
