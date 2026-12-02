using FluentAssertions;
using NSubstitute;
using SubPay.Core.Entities;
using SubPay.Core.Enums;
using SubPay.Core.Events;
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
        var cacheService = Substitute.For<ICacheService>();
        var eventBus = Substitute.For<IEventBus>();

        repository.GetForUpdateAsync(subscriptionId, Arg.Any<CancellationToken>()).Returns(subscription);

        var handler = new ActivateSubscriptionCommandHandler(repository, cacheService, eventBus);
        var command = new ActivateSubscriptionCommand(subscriptionId);

        var result = await handler.Handle(command, CancellationToken.None);

        result.Should().BeTrue();

        subscription.Status.Should().Be(SubscriptionStatus.Ativa);

        await repository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());

        // Verifica se o cache foi limpo
        await cacheService.Received(1).RemoveAsync("metrics", Arg.Any<CancellationToken>());

        await eventBus.Received(1).PublishAsync(Arg.Is<SubscriptionActivatedIntegrationEvent>(e =>
            e.SubscriptionId == subscription.Id
            && e.EventId != Guid.Empty),
            Arg.Any<string?>(),
            Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task Handle_WhenSubscriptionDoesNotExist_ShouldReturnFalseAndNotSaveChanges()
    {
        var subscriptionId = Guid.NewGuid();

        var repository = Substitute.For<ISubscriptionRepository>();

        repository.GetForUpdateAsync(subscriptionId, Arg.Any<CancellationToken>()).Returns((Subscription?)null);

        var cacheService = Substitute.For<ICacheService>();
        var eventBus = Substitute.For<IEventBus>();
        var handler = new ActivateSubscriptionCommandHandler(repository, cacheService, eventBus);
        var command = new ActivateSubscriptionCommand(subscriptionId);

        var result = await handler.Handle(command, CancellationToken.None);

        result.Should().BeFalse();

        await repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

        // Se a subscrição não existia, a cache NÃO DEVE ser invalidada desnecessariamente!
        await cacheService.DidNotReceive().RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());

        await eventBus.DidNotReceive().PublishAsync(Arg.Any<SubscriptionActivatedIntegrationEvent>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());


    }
}
