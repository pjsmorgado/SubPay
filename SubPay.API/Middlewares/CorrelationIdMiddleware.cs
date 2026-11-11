using Serilog;
using Serilog.Context;

namespace SubPay.API.Middlewares;

public class CorrelationIdMiddleware
{
    private readonly RequestDelegate _next;
    private const string CorrelationIdHeaderName = "X-Correlation-ID";

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    // Injetamos o IDiagnosticContext do Serilog no InvokeAsync!
    public async Task InvokeAsync(HttpContext context, IDiagnosticContext diagnosticContext)
    {
        var correlationId = context.Request.Headers[CorrelationIdHeaderName].FirstOrDefault()
                            ?? Guid.NewGuid().ToString();

        context.Response.Headers.TryAdd(CorrelationIdHeaderName, correlationId);

        // 1. Injeta na linha de resumo do RequestLogging (HTTP GET ... responded 200)
        diagnosticContext.Set("CorrelationId", correlationId);

        // 2. Injeta em todas as linhas internas disparadas pelos Handlers
        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await _next(context);
        }
    }
}