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

        //Act
        var command = new CreateSubscriptionCommand("Paulo", "paulo@test.com", 100m, "EUR", SubscriptionPlanType.Mensal);
        repository.AddAsync(Arg.Any<Subscription>(), Arg.Any<CancellationToken>()).Returns(expectedId);

        var handler = new CreateSubscriptionCommandHandler(repository);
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

    }

}
