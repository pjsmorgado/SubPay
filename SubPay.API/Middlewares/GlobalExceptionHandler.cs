using Microsoft.AspNetCore.Diagnostics;

namespace SubPay.API.Middlewares
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            if (exception is FluentValidation.ValidationException validationException)
            {
                httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                httpContext.Response.ContentType = "application/json";

                var errors = validationException.Errors.Select(e => new { e.PropertyName, e.ErrorMessage });

                await httpContext.Response.WriteAsJsonAsync(new { Message = "Erros de validação.", Errors = errors }, cancellationToken);

                return await new ValueTask<bool>(true);
            }

            return await new ValueTask<bool>(false);
        }
    }
}
