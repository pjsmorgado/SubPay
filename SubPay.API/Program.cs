using Azure.Identity;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Quartz;
using Serilog;
using SubPay.API.Endpoints;
using SubPay.API.Middlewares;
using SubPay.API.Security;
using SubPay.Billing.Grpc;
using SubPay.Core.Common;
using SubPay.Core.Features.Users;
using SubPay.Core.Features.Users.Commands;
using SubPay.Core.Interfaces;
using SubPay.Infrastructure.BackgroundJobs;
using SubPay.Infrastructure.Data;
using SubPay.Infrastructure.Messaging;
using SubPay.Infrastructure.Repositories;
using SubPay.Infrastructure.Security;
using SubPay.Infrastructure.Services;
using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);//Carrega automaticamente as configuracoes o appsettings.json



// Só se liga ao Azure Key Vault se houver uma variável "KeyVaultUri" configurada (ex: Produção na Azure!)
var keyVaultUri = builder.Configuration["KeyVaultUri"];
if (!string.IsNullOrWhiteSpace(keyVaultUri))
{
    builder.Configuration.AddAzureKeyVault(
        new Uri(keyVaultUri),
        new DefaultAzureCredential());
}

var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("DefaultConnection não encontrada.");

var redisConnection = builder.Configuration.GetConnectionString("Redis") ?? throw new InvalidOperationException("Redis connection string não encontrada.");

builder.Services.AddHealthChecks()
    // 1. Sonda de Liveness (Self-check do processo C# sem tocar na rede)
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: new[] { "live" })
    // 2. Sonda de Readiness (Valida conexão física ao SQL Server no Docker/Azure)
    .AddSqlServer(
        connectionString: defaultConnection,
        name: "sqlserver",
        tags: new[] { "ready" })

    // 3. Sonda de Readiness (Dispara um PING ao contentor do Redis)
    .AddRedis(
        redisConnectionString: redisConnection,
        name: "redis",
        tags: new[] { "ready" });

// ==========================================
// AGENDAMENTO AVANÇADO COM QUARTZ.NET
// ==========================================
builder.Services.AddQuartz(q =>
{
    // 1. Identificador único do Job
    var jobKey = new JobKey("ExpireSubscriptionsJob");
    q.AddJob<ExpireSubscriptionsJob>(opts => opts.WithIdentity(jobKey));

    // 2. O Trigger com a Expressão Cron (a cada minuto para teste visual)
    q.AddTrigger(opts => opts
        .ForJob(jobKey)
        .WithIdentity("ExpireSubscriptionsJob-trigger")
    // O PADRÃO DE PRODUÇÃO: Corre rigorosamente às 00:00:00 de todos os dias
    .WithCronSchedule("0 0 0 * * ?")
    );
});

var billingGrpcUrl = builder.Configuration["GrpcSettings:BillingUrl"]
    ?? throw new InvalidOperationException("GrpcSettings:BillingUrl não configurada.");

// Regista o cliente HTTP/2 gerido com pool de conexões!
builder.Services.AddGrpcClient<BillingRisk.BillingRiskClient>(options =>
{
    options.Address = new Uri(billingGrpcUrl);
});

builder.Services.AddScoped<IBillingRiskService, GrpcBillingRiskService>();

// 3. O Hosted Service que arranca o motor em segundo plano com Graceful Shutdown
builder.Services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);

builder.Services.AddSingleton<IEventBus, RabbitMqEventBus>();

builder.Services.AddSerilog((services, configuration) =>
    {
        configuration.ReadFrom.Configuration(builder.Configuration);
    });
// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
//builder.Services.AddSwaggerGen();

builder.Services.AddSwaggerGen(options =>
{
    // 1. Definimos o esquema de segurança que o Swagger vai apresentar na UI
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Inoduza o teu token JWT desta forma: Bearer {teu_token}"
    });

    // 2. Forçamos o Swagger a aplicar este token globalmente em todas as rotas que exijam segurança
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });




    // 3. Documento da Versão 1
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Version = "v1",
        Title = "SubPay API - V1",
        Description = "API para gestão de subscrições e utilizadores"
    });

    // 4. Documento da Versão 2
    options.SwaggerDoc("v2", new OpenApiInfo
    {
        Version = "v2",
        Title = "SubPay API - V2",
        Description = "API para gestão de subscrições e utilizadores"
    });

    // 5. O Filtro Inteligente para Minimal APIs (Substitui o teu antigo por este)
    options.DocInclusionPredicate((docName, apiDesc) =>
    {
        // Vamos buscar o caminho do URL da rota (ex: "api/v1/subscriptions")
        var relativePath = apiDesc.RelativePath ?? "";

        // Se o documento atual ser "v1", a rota só entra se o URL contiver "/api/v1/"
        // Se o documento atual ser "v2", a rota só entra se o URL contiver "/api/v2/"
        return relativePath.Contains($"api/{docName}/");
    });
});

// ==========================================
// FASE 1: O CONSTRUTOR (Injeção de Dependências)
// ==========================================

// 2. Registar o EF Core (Já tinhas)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString, b => b.MigrationsAssembly("SubPay.Infrastructure")));

// [ADICIONAR ISTO]: Registar o Repositório do Padrão DDD
// Usamos "AddScoped" porque queremos que uma nova instância do repositório seja criada por cada requisição HTTP
builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();

builder.Services.AddScoped<ISubscriptionReadRepository, SubscriptionReadRepository>();

// Registamos o gerador de tokens para o Handler do MediatR conseguir utilizá-lo
builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

builder.Services.AddScoped<IUserRepository, UserRepository>();

builder.Services.AddScoped<IPasswordService, PasswordService>();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// 1. Ensinamos o .NET a ligar o IDistributedCache ao container Docker do Redis
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis");
    options.InstanceName = "SubPay_";
});

// 2. Registamos a nossa abstração tipada do Core
builder.Services.AddScoped<ICacheService, RedisCacheService>();


// [ADICIONAR ISTO]: Inicializar o MediatR com Assembly Scanning
// Dizemos ao MediatR para varrer o assembly (projeto) onde o "CreateSubscriptionCommand" está definido.
// Ele vai encontrar automaticamente o Handler e registá-lo!
//builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(CreateSubscriptionCommand).Assembly));

// 2. A CORREÇÃO: Regista o Behavior de forma nativa e limpa dentro do AddMediatR
builder.Services.AddMediatR(cfg =>
{
    // Regista os Handlers do teu Assembly
    cfg.RegisterServicesFromAssembly(typeof(RegisterUserCommand).Assembly);

    // ESTA LINHA: Adiciona o teu comportamento global de validação nativamente
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});

// Regista todos os validadores que herdam de AbstractValidator dentro do Assembly do Core
builder.Services.AddValidatorsFromAssembly(typeof(RegisterUserCommandValidator).Assembly);

// Regista o comportamento de pipeline no MediatR
//builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
builder.Services.AddCors(options =>
{
    options.AddPolicy("SubPayCorsPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:5173", "http://localhost:4200")
            .AllowAnyMethod()   // Permite GET, POST, PUT, DELETE, etc.
            .AllowAnyHeader();  // Permite Authorization, Content-Type, etc.
    });
});

builder.Services.AddAuthorization();

// 1. Extraímos a string da chave secreta que escreveste no teu appsettings.json
var jwtSecret = builder.Configuration["JwtSettings:Secret"]
                ?? throw new InvalidOperationException("A chave JWT Secret não foi configurada.");

// Transformamos a string de texto cru em bytes na memória R        AM
var keyBytes = Encoding.UTF8.GetBytes(jwtSecret);

// 2. Ensinamos o .NET Core a ativar o pipeline de autenticação do JWT Bearer
builder.Services.AddAuthentication(options =>
{
    // Definimos que o padrão de segurança da API será o Bearer Token
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    // Configuramos as regras estritas de validação do Token
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true, // Força o .NET a validar a assinatura com a nossa chave simétrica
        IssuerSigningKey = new SymmetricSecurityKey(keyBytes), // Injeta a nossa Symmetric Security Key baseada nos bytes

        ValidateIssuer = false,   // Por agora desativamos a validação do emissor (quem gerou)
        ValidateAudience = false, // Por agora desativamos a validação do recetor (quem consome)
        ClockSkew = TimeSpan.Zero // Remove a tolerância de tempo padrão de 5 minutos para expiração do token
    };
});


var app = builder.Build();


app.UseExceptionHandler();

// 3. Ativar o Swagger no ambiente de Desenvolvimento
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "SubPay.API v1");
        c.SwaggerEndpoint("/swagger/v2/swagger.json", "SubPay.API v2");
    });

}

app.UseHttpsRedirection();

app.UseSerilogRequestLogging();

// O nosso rastreador de transações:
app.UseMiddleware<CorrelationIdMiddleware>();

// 2. O CORS tem de estar AQUI! 
// Porquê? Porque os pedidos "OPTIONS" têm de ser respondidos ANTES de baterem na autenticação!
app.UseCors("SubPayCorsPolicy");

// [ORDEM CORRETA]: A segurança monta a barreira primeiro
app.UseAuthentication(); // 1. Quem és tu?
app.UseAuthorization();  // 2. O que podes fazer?


// 1. Sonda de Liveness (Rápida, sem I/O de rede - usada pelo Auto-Heal para saber se o processo vive)
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live")
});

// 2. Sonda de Readiness (Completa - usada pelo Load Balancer para saber se pode enviar clientes)
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = WriteHealthCheckResponse
});

// [ORDEM CORRETA]: As rotas do negócio só são ativadas se passarem a barreira anterior
app.MapSubscriptionEndpoints();
app.MapUserEndpoints();


static Task WriteHealthCheckResponse(HttpContext context, HealthReport report)
{
    context.Response.ContentType = "application/json";

    var response = new
    {
        status = report.Status.ToString(),
        totalDuration = $"{report.TotalDuration.TotalMilliseconds:F2} ms",
        dependencies = report.Entries.Select(e => new
        {
            component = e.Key,
            status = e.Value.Status.ToString(),
            duration = $"{e.Value.Duration.TotalMilliseconds:F2} ms",
            description = e.Value.Description,
            error = e.Value.Exception?.Message
        })
    };

    return context.Response.WriteAsync(JsonSerializer.Serialize(response, new JsonSerializerOptions { WriteIndented = true }));
}




app.Run();
















