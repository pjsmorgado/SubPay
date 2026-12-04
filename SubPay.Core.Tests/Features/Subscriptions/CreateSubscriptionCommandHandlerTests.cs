using FluentAssertions;
using NSubstitute;
using SubPay.Core.Entities;
using SubPay.Core.Enums;
using SubPay.Core.Features.Subscriptions;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Tests.Features.Subscriptions;

public class CreateSubscriptionCommandHandlerTests
{
    [Fact]
    public async Task Handle_WhenCommandIsValid_ShouldInstantiateSubscriptionAndReturnId()
    {
        var expectedId = Guid.NewGuid();

        // Arrange
        var repository = Substitute.For<ISubscriptionRepository>();
        var cacheService = Substitute.For<ICacheService>();
        var billingRiskService = Substitute.For<IBillingRiskService>();

        //Act
        var command = new CreateSubscriptionCommand("Paulo", "paulo@test.com", 100m, "EUR", SubscriptionPlanType.Mensal);
        repository.AddAsync(Arg.Any<Subscription>(), Arg.Any<CancellationToken>()).Returns(expectedId);
        billingRiskService.HasOverdueInvoicesAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);

        var handler = new CreateSubscriptionCommandHandler(repository, cacheService, billingRiskService);
        var result = await handler.Handle(command, CancellationToken.None);

        //assert
        result.Should().Be(expectedId);

        await repository.Received(1).AddAsync(Arg.Is<Subscription>(s =>
            s.CustomerName == command.CustomerName &&
            s.Email == command.Email &&
            s.Amount == command.Amount &&
            s.Currency == command.Currency &&
            s.PlanType == command.Plantype
        ), Arg.Any<CancellationToken>());

        // Verifica se o cache foi limpo
        await cacheService.Received(1).RemoveAsync("metrics", Arg.Any<CancellationToken>());

    }

    [Fact]
    public async Task Handle_WhenCustomerHasOverdueInvoices_ShouldThrowInvalidOperationExceptionAndNotSave()
    {
        // Arrange
        var repository = Substitute.For<ISubscriptionRepository>();
        var cacheService = Substitute.For<ICacheService>();
        var billingRiskService = Substitute.For<IBillingRiskService>();
        var command = new CreateSubscriptionCommand("Paulo", "paulo@test.com", 100m, "EUR", SubscriptionPlanType.Mensal);

        billingRiskService.HasOverdueInvoicesAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);

        var handler = new CreateSubscriptionCommandHandler(repository, cacheService, billingRiskService);

        Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Não é possível criar a subscrição: o cliente possui faturas em atraso.");

        // Verifica que a subscrição não foi salva
        await repository.DidNotReceive().AddAsync(Arg.Any<Subscription>(), Arg.Any<CancellationToken>());
        await cacheService.DidNotReceive().RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
