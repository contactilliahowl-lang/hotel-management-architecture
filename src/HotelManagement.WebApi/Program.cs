using HotelManagement.Application;
using HotelManagement.Application.Common;
using HotelManagement.Domain.Common;
using HotelManagement.Infrastructure;
using HotelManagement.WebApi;

// Composition root: тут і тільки тут зводяться разом абстракції та їхні реалізації.
var builder = WebApplication.CreateBuilder(args);
var dataDirectory = builder.Configuration["DataDirectory"] ?? builder.Environment.ContentRootPath;

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddInfrastructure(dataDirectory);
builder.Services.AddApplication(); // сценарії обох контекстів + обробники подій
// Swagger UI для ручного тестування API.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
HotelManagement.Infrastructure.DependencyInjection.InitializeDatabases(app.Services);

// Перетворення помилок Domain/Application на HTTP-відповіді (контролери не ловлять винятки самі).
app.Use(async (context, next) =>
{
    try { await next(context); }
    catch (Exception ex) when (ex is DomainRuleException or ApplicationRuleException or NotFoundException or ConflictException)
    {
        context.Response.StatusCode = ex switch
        {
            NotFoundException => StatusCodes.Status404NotFound,
            ConflictException => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };
        await context.Response.WriteAsJsonAsync(new { error = ex.Message });
    }
});

app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/", () => Results.Content(HomePage.Html, "text/html; charset=utf-8")).ExcludeFromDescription();
app.MapGuestEndpoints();
app.MapReservationEndpoints();
app.MapEventConsumerEndpoints();
app.Run();
