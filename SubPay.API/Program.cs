using Microsoft.EntityFrameworkCore;
using SubPay.API.Endpoints;
using SubPay.Core.Features.Subscriptions;
using SubPay.Core.Interfaces;
using SubPay.Infrastructure.Data;
using SubPay.Infrastructure.Repositories;


var builder = WebApplication.CreateBuilder(args);//Carrega automaticamente as configuracoes o appsettings.json

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ==========================================
// FASE 1: O CONSTRUTOR (Injeção de Dependências)
// ==========================================

// 2. Registar o EF Core (Já tinhas)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString, b => b.MigrationsAssembly("SubPay.API")));

// [ADICIONAR ISTO]: Registar o Repositório do Padrão DDD
// Usamos "AddScoped" porque queremos que uma nova instância do repositório seja criada por cada requisição HTTP
builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();

// [ADICIONAR ISTO]: Inicializar o MediatR com Assembly Scanning
// Dizemos ao MediatR para varrer o assembly (projeto) onde o "CreateSubscriptionCommand" está definido.
// Ele vai encontrar automaticamente o Handler e registá-lo!
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(CreateSubscriptionCommand).Assembly));


var app = builder.Build();

// 3. Ativar o Swagger no ambiente de Desenvolvimento
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "SubPay.API v1");
    });
}

app.UseHttpsRedirection();

// 4. Criar um endpoint básico para o Swagger ter conteúdo para renderizar
app.MapGet("/api/health", () => Results.Ok(new { Status = "Healthy", Timestamp = DateTime.UtcNow }))
   .WithName("GetHealth");

app.MapSubscriptionEndpoints();

app.Run();
