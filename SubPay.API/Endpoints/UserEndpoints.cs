using MediatR;
using SubPay.Core.Features.Security;
using SubPay.Core.Features.Users.Commands;

namespace SubPay.API.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/v1/users").WithTags("Users");

        group.MapPost("/register", CreateUser)
                .WithName("CreateUser");

        group.MapPost("/login", Login).WithName("Login");


    }

    private static async Task<IResult> Login(LoginCommand command, IMediator mediator)
    {
        if (string.IsNullOrWhiteSpace(command.Email) || string.IsNullOrWhiteSpace(command.Password)) return Results.BadRequest(new { Message = "Dados inválidos. O Email e Password são dados obrigatórios" });

        var token = await mediator.Send(command);

        if (string.IsNullOrWhiteSpace(token)) return Results.Unauthorized();


        return Results.Ok(new { AccessToken = token, Tokentype = "Bearer" });
    }

    private static async Task<IResult> CreateUser(RegisterUserCommand command, IMediator mediator)
    {
        // Enviamos o comando para o "aeroporto" do MediatR. 
        // Ele vai procurar o Handler que criaste no Core de forma 100% automática!
        var userId = await mediator.Send(command);

        // Devolvemos o estado 201 Created com o ID gerado pelo repositório
        return Results.Created($"/api/v1/users/{userId}", new { Id = userId });
    }
}
