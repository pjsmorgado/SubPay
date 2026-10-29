using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace SubPay.API.Middlewares
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            _logger.LogError(exception, "Erro capturado no pipeline global: {Message}", exception.Message);

            var (statusCode, problemDetails) = exception switch
            {
                FluentValidation.ValidationException validationEx => (
                    StatusCodes.Status400BadRequest,
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Title = "Erros de Validação",
                        Detail = "Ocorreram um ou mais erros de validação nos dados enviados.",
                        Extensions = { ["errors"] = validationEx.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }) }
                    }),

                InvalidOperationException invalidOpEx => (
                    StatusCodes.Status400BadRequest, // ou Status409Conflict
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Title = "Violação de Regra de Negócio",
                        Detail = invalidOpEx.Message // <- Aqui chega a mensagem da tua Entidade Subscription!
                    }),

                KeyNotFoundException notFoundEx => (
                    StatusCodes.Status404NotFound,
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status404NotFound,
                        Title = "Registo Não Encontrado",
                        Detail = notFoundEx.Message
                    }),

                _ => (
                    StatusCodes.Status500InternalServerError,
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status500InternalServerError,
                        Title = "Erro Interno do Servidor",
                        Detail = "Ocorreu um erro inesperado no sistema. Por favor, tente novamente mais tarde."
                    })
            };


            httpContext.Response.StatusCode = statusCode;
            httpContext.Response.ContentType = "application/problem+json";

            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

            // Devolvemos true garantindo que NENHUMA exceção salta para fora sem ser tratada e formatada
            return true;
        }
    }
}
