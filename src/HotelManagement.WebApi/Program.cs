using HotelManagement.Application;
using HotelManagement.Infrastructure;
using HotelManagement.WebApi;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseDefaultServiceProvider(o => { o.ValidateOnBuild = true; o.ValidateScopes = true; });

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddInfrastructure(o =>
    o.DataDirectory = builder.Configuration["DataDirectory"] ?? builder.Environment.ContentRootPath);
builder.Services.AddApplication();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApplicationExceptionHandler>();
// зламаний JSON теж повертаємо як ProblemDetails
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().Initialize();

app.UseExceptionHandler();

app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/", () => Results.Content(HomePage.Html, "text/html; charset=utf-8")).ExcludeFromDescription();
// усі ендпоінти проходять через валідацію FluentValidation
var api = app.MapGroup("").AddEndpointFilterFactory(ValidationFilter.Factory);
api.MapGuestEndpoints();
api.MapReservationEndpoints();
api.MapEventConsumerEndpoints();
app.Run();
