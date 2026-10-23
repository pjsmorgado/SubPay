using MediatR;
using SubPay.Core.Features.Security;
using SubPay.Core.Features.Subscriptions;
using SubPay.Core.Features.Users.Commands;
using System.Text.RegularExpressions;


namespace SubPay.API.Endpoints;

// A classe e o método TÊM de ser estáticos para funcionar como Extension Method
public static class SubscriptionEndpoints
{
    // O "this WebApplication app" indica que estamos a injetar este método diretamente na classe app do Program.cs
    public static void MapSubscriptionEndpoints(this WebApplication app)
    {
        // Termo Técnico: Route Grouping. Criamos um grupo com o prefixo comum.
        // Assim, todas as rotas aqui dentro herdam automaticamente o "/api/subscriptions"
        var group_v1 = app.MapGroup("/api/v1/subscriptions").WithTags("Subscriptions");


        // Mapeamos o POST. Como o grupo já tem o caminho, a rota aqui é apenas "/"
        group_v1.MapPost("/", CreateSubscription)
             .WithName("CreateSubscription");

        group_v1.MapGet("/", GetAllSubscriptions)
            .WithName("GetAllSubscriptions");

        group_v1.MapGet("/{Id}", GetSubscriptionById)
            .WithName("GetSubscriptionById");

        group_v1.MapPut("/{Id}/Cancel", CancelSubscriptionById)
            .WithName("CancelSubscriptionById");

        group_v1.MapPut("/{Id}/activate", ActivateSubscription)
            .WithName("ActivateSubscriptionById");

        group_v1.MapPut("/{Id}/email", UpdateSubscriptionEmail)
            .WithName("UpdateSubscriptionEmail");

        group_v1.MapPut("/{Id}/amount", UpdateSubscriptionAmount)
            .WithName("UpdateSubscriptionAmount");

        group_v1.MapPut("/{Id}/discount", SetSubscriptionDiscount)
            .WithName("SetSubscriptionDiscount");

        group_v1.MapPut("/{Id}/change-plan", ChangeSubscriptionPlan)
            .WithName("ChangeSubscriptionPlan");

        group_v1.MapDelete("/{Id}", DeleteSubscription)
            .WithName("DeleteSubscription").RequireAuthorization(policy => policy.RequireRole("Admin"));

        group_v1.MapPost("/login", Login).WithName("Login");


        var group_v2 = app.MapGroup("/api/v2/users").WithTags("Users");

        group_v2.MapPost("/register", CreateUser)
            .WithName("CreateUser");
    }

    private static async Task<IResult> Login(LoginCommand command, IMediator mediator)
    {
        if (string.IsNullOrWhiteSpace(command.Email) || string.IsNullOrWhiteSpace(command.Password)) Results.BadRequest(new { Message = "Dados inválidos. O Email e Password são dados obrigatórios" });

        var token = await mediator.Send(command);

        if (string.IsNullOrWhiteSpace(token)) return Results.Unauthorized();


        return Results.Ok(new { AccessToken = token, Tokentype = "Bearer" });
    }

    // 1. Alteramos o primeiro parâmetro para receber o Command diretamente do JSON
    // 2. Injetamos o IMediator no segundo parâmetro em vez do DbContext
    private static async Task<IResult> CreateSubscription(CreateSubscriptionCommand command, IMediator mediator)
    {
        // Validação básica defensiva nas propriedades do comando
        if (string.IsNullOrWhiteSpace(command.CustomerName) || command.Amount <= 0)
        {
            return Results.BadRequest(new { Message = "Dados inválidos. O nome é obrigatório e o valor deve ser maior que zero." });
        }

        // Enviamos o comando para o "aeroporto" do MediatR. 
        // Ele vai procurar o Handler que criaste no Core de forma 100% automática!
        Guid subscriptionId = await mediator.Send(command);

        // Devolvemos o estado 201 Created com o ID gerado pelo repositório
        return Results.Created($"/api/subscriptions/{subscriptionId}", new { Id = subscriptionId });
    }

    private static async Task<IResult> GetAllSubscriptions(IMediator mediator)
    {
        var query = new GetAllSubscriptionsQuery();

        var Subscriptions = await mediator.Send(query);

        return Results.Ok(Subscriptions);
    }

    private static async Task<IResult> GetSubscriptionById(Guid id, IMediator mediator)
    {
        if (id == Guid.Empty) return Results.BadRequest(new { Message = "Dados inválidos. O Id da subscrição é obrigatório." });

        var query = new GetSubscriptionByIdQuery(id);

        var subscription = await mediator.Send(query);

        if (subscription == null || subscription.Id == Guid.Empty)
            return Results.NotFound("Subscrição não encontrada.");


        return Results.Ok(subscription);
    }

    private static async Task<IResult> CancelSubscriptionById(Guid id, IMediator mediator)
    {
        if (id == Guid.Empty) return Results.BadRequest(new { Message = "Dados inválidos. O Id da subscrição é obrigatório." });


        var CancelSubscriptionCommand = new CancelSubscriptionCommand(id);

        var cancelado = await mediator.Send(CancelSubscriptionCommand);

        // Se o Handler devolveu "false" (porque o ID não existia ou já estava inativo),
        // respondemos com um BadRequest a avisar que a operação falhou
        if (!cancelado)
        {
            return Results.BadRequest(new { Message = "Não foi possível cancelar a subscrição. Verifique se o ID existe ou se já se encontra inativa." });
        }

        // Se devolveu "true", respondemos com o estado HTTP 200 (Ok)
        return Results.Ok(new { Message = "Subscrição cancelada com sucesso!", Status = true });
    }

    private static async Task<IResult> ActivateSubscription(Guid id, IMediator mediator)
    {
        if (id == Guid.Empty) return Results.BadRequest(new { Message = "Dados inválidos. O Id da subscrição é obrigatório." });

        var activationSubscriptionById = new ActivateSubscriptionCommand(id);

        var ativado = await mediator.Send(activationSubscriptionById);

        if (!ativado)
        {
            return Results.BadRequest(new { Message = "Não foi possível ativar a subscrição. Verifique se o ID existe ou se já se encontra ativa." });
        }

        return Results.Ok(new { Message = "Aivacao efetuada com sucesso.", Status = true });

    }

    private static async Task<IResult> UpdateSubscriptionEmail(Guid id, string newEmail, IMediator mediator)
    {
        if (id == Guid.Empty) return Results.BadRequest(new { Message = "Dados inválidos. O Id da subscrição é obrigatório." });
        if (string.IsNullOrWhiteSpace(newEmail)) return Results.BadRequest(new { Message = "Dados inválidos. O email da subscrição é obrigatório." });

        const string pattern =
            @"^[^@\s]+@[^@\s]+\.[^@\s]+$";

        bool emailIsValid = Regex.IsMatch(newEmail, pattern);

        if (!emailIsValid) return Results.BadRequest(new { Message = "Introduza um email válido." });

        var UpdateSubscriptionEmailCommand = new UpdateSubscriptionEmailCommand(id, newEmail);

        var emailUpdated = await mediator.Send(UpdateSubscriptionEmailCommand);

        if (!emailUpdated) return Results.BadRequest(new { Message = "Registo não encontrado ou email não atualizado." });


        return Results.Ok(new { Message = "Email atualizado com sucesso." });
    }

    private static async Task<IResult> UpdateSubscriptionAmount(Guid id, decimal amount, IMediator mediator)
    {
        if (id == Guid.Empty) return Results.BadRequest(new { Message = "Dados inválidos. O Id da subscrição é obrigatório." });
        if (amount <= 0) return Results.BadRequest(new { Message = "Dados inválidos. Tem de indicar um valor superior a zero." });

        var updateSubscriptionAmountCommand = new UpdateSubscriptionAmountCommand(id, amount);

        var subscriptionUpdated = await mediator.Send(updateSubscriptionAmountCommand);

        if (!subscriptionUpdated) return Results.BadRequest(new { Message = "Não foi possivel proceder a atualizacao das subscricao" });

        return Results.Ok("Valor da subscricao alterado com sucesso.");
    }

    private static async Task<IResult> SetSubscriptionDiscount(Guid Id, decimal DiscountAmount, IMediator mediator)
    {
        if (Id == Guid.Empty) return Results.BadRequest(new { Message = "Dados inválidos. O Id da subscrição é obrigatório." });
        if (DiscountAmount <= 0) return Results.BadRequest(new { Message = "Dados inválidos. Tem de indicar um valor superior a zero." });

        var SetSubscriptionDiscountCommand = new SetSubscriptionDiscountCommand(Id, DiscountAmount);

        var discountApplied = await mediator.Send(SetSubscriptionDiscountCommand);

        if (!discountApplied) return Results.BadRequest(new { Message = "Desconto nao aplicado." });

        return Results.Ok("Desconto aplicado com sucesso.");

    }

    private static async Task<IResult> ChangeSubscriptionPlan(Guid Id, string NewPlanName, decimal NewAmount, IMediator mediator)
    {
        if (Id == Guid.Empty) return Results.BadRequest(new { Message = "Dados inválidos. O Id da subscrição é obrigatório." });
        if (NewAmount <= 0) return Results.BadRequest(new { Message = "Dados inválidos. Tem de indicar um valor superior a zero." });
        if (string.IsNullOrWhiteSpace(NewPlanName)) return Results.BadRequest(new { Message = "Tem de indicar o plano pretendido." });

        var ChangeSubscriptionPlanCommand = new ChangeSubscriptionPlanCommand(Id, NewPlanName, NewAmount);

        var changedPlan = await mediator.Send(ChangeSubscriptionPlanCommand);

        if (!changedPlan) return Results.BadRequest(new { Message = "Plano nao alterado." });

        return Results.Ok("Plano alterado com sucesso.");
    }

    //[Authorize]
    private static async Task<IResult> DeleteSubscription(Guid Id, IMediator mediator)
    {
        if (Id == Guid.Empty) return Results.BadRequest(new { Message = "Dados inválidos. O Id da subscrição é obrigatório." });


        var DeleteSubscriptionCommand = new DeleteSubscriptionCommand(Id);

        var recordDeleted = await mediator.Send(DeleteSubscriptionCommand);

        if (!recordDeleted) return Results.BadRequest(new { Message = "Não foi possivel apagar a subscricao." });

        return Results.Ok("Subscricao removida com sucesso.");
    }

    private static async Task<IResult> CreateUser(RegisterUserCommand command, IMediator mediator)
    {
        // Validação básica defensiva nas propriedades do comando
        //if (string.IsNullOrWhiteSpace(command.Email)) return Results.BadRequest(new { Message = "Dados inválidos. O email é obrigatório." });
        //if (string.IsNullOrWhiteSpace(command.Name)) return Results.BadRequest(new { Message = "Dados inválidos. O Nome é obrigatório." });
        //if (string.IsNullOrWhiteSpace(command.Password)) return Results.BadRequest(new { Message = "Dados inválidos. A Password é obrigatória." });

        //const string pattern =
        //    @"^[^@\s]+@[^@\s]+\.[^@\s]+$";

        //bool emailIsValid = Regex.IsMatch(command.Email, pattern);

        //if (!emailIsValid) return Results.BadRequest(new { Message = "Introduza um email válido." });

        // Enviamos o comando para o "aeroporto" do MediatR. 
        // Ele vai procurar o Handler que criaste no Core de forma 100% automática!
        var userId = await mediator.Send(command);

        // Devolvemos o estado 201 Created com o ID gerado pelo repositório
        return Results.Created($"/api/v2/users/{userId}", new { Id = userId });
    }
}
