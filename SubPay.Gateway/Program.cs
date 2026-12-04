using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// 1. Configurar o Escudo de Rate Limiting (Proteção contra abusos e DDoS)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddFixedWindowLimiter("fixed-window", opt =>
    {
        opt.PermitLimit = 3;                   // Máximo 3 requisições...
        opt.Window = TimeSpan.FromSeconds(10); // ...numa janela de 10 segundos!
        opt.QueueLimit = 0;                    // Ultrapassou? Barra imediatamente com 429!
    });
});

// 2. Registar o motor do YARP lendo as regras do appsettings.json
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.UseHttpsRedirection();

// 3. O Rate Limiter atua ANTES do Proxy encaminhar o tráfego para trás!
app.UseRateLimiter();

// 4. O YARP assume o controlo das rotas mapeadas
app.MapReverseProxy();

app.Run();