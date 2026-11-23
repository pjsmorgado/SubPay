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

        //Act
        var command = new CreateSubscriptionCommand("Paulo", "paulo@test.com", 100m, "EUR", SubscriptionPlanType.Mensal);
        repository.AddAsync(Arg.Any<Subscription>(), Arg.Any<CancellationToken>()).Returns(expectedId);

        var handler = new CreateSubscriptionCommandHandler(repository, cacheService);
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

}
