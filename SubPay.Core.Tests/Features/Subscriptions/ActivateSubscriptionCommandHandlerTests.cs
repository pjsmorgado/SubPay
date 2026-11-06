using FluentAssertions;
using NSubstitute;
using SubPay.Core.Entities;
using SubPay.Core.Enums;
using SubPay.Core.Features.Subscriptions;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Tests.Features.Subscriptions;

public class ActivateSubscriptionCommandHandlerTests
{
    [Fact]
    public async Task Handle_WhenSubscriptionExists_ShouldActivateAndSaveChanges()
    {

        var subscriptionId = Guid.NewGuid();
        var subscription = new Subscription("Paulo", "paulo@test.com", 100m, "EUR", SubscriptionPlanType.Mensal);

        var repository = Substitute.For<ISubscriptionRepository>();

        repository.GetForUpdateAsync(subscriptionId, Arg.Any<CancellationToken>()).Returns(subscription);

        var handler = new ActivateSubscriptionCommandHandler(repository);
        var command = new ActivateSubscriptionCommand(subscriptionId);

        var result = await handler.Handle(command, CancellationToken.None);

        result.Should().BeTrue();

        subscription.Status.Should().Be(SubscriptionStatus.Ativa);

        await repository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());

    }

    [Fact]
    public async Task Handle_WhenSubscriptionDoesNotExist_ShouldReturnFalseAndNotSaveChanges()
    {
        var subscriptionId = Guid.NewGuid();

        var repository = Substitute.For<ISubscriptionRepository>();

        repository.GetForUpdateAsync(subscriptionId, Arg.Any<CancellationToken>()).Returns((Subscription?)null);

        var handler = new ActivateSubscriptionCommandHandler(repository);
        var commnad = new ActivateSubscriptionCommand(subscriptionId);

        var result = await handler.Handle(commnad, CancellationToken.None);

        result.Should().BeFalse();

        await repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());


    }
}
