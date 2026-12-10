using HotelManagement.Application.Common;
using HotelManagement.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
namespace HotelManagement.WebApi;

public sealed class ApplicationExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Ресурс не знайдено."),
            ConflictException => (StatusCodes.Status409Conflict, "Конфлікт даних."),
            DomainRuleException or ApplicationRuleException => (StatusCodes.Status400BadRequest, "Порушено бізнес-правило."),
            BadHttpRequestException bad => (bad.StatusCode, "Некоректний формат запиту."),
            _ => (0, null)
        };
        if (status == 0) return false;

        http.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = exception,
            ProblemDetails = { Status = status, Title = title, Detail = exception.Message }
        });
    }
}
