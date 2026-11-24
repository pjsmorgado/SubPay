using FluentAssertions;
using SubPay.Core.Entities;
using SubPay.Core.Enums;

namespace SubPay.Core.Tests.Entities
{
    public class SubscriptionTests
    {
        [Fact]
        public void Constructor_WhenPlanTypeIsAnual_ShouldSetEndDateToOneYearAhead()
        {
            // 1. Arrange (Preparação do cenário)
            var planType = SubscriptionPlanType.Anual;

            // 2. Act (Execução da ação a testar)
            var subscription = new Subscription(
                customerName: "Paulo Morgado",
                email: "paulo@test.com",
                amount: 100m,
                currency: "EUR",
                planType: planType
            );

            // 3. Assert (Verificação com FluentAssertions)
            subscription.EndDate.Should().BeCloseTo(DateTime.UtcNow.AddYears(1), precision: TimeSpan.FromSeconds(2));
            subscription.Status.Should().Be(SubscriptionStatus.Pendente);
        }

        [Fact]
        public void Activation_WhenSubscriptionIsAlreadyActive_ShouldThrowInvalidOperationException()
        {

            var subscription = new Subscription("Paulo", "paulo@test.com", 100m, "EUR", SubscriptionPlanType.Mensal);
            subscription.Activate();

            Action act = () => subscription.Activate();

            act.Should().Throw<InvalidOperationException>().WithMessage("A subscrição já se encontra ativa.");
        }

        [Theory]
        [InlineData(SubscriptionPlanType.Mensal, 1)]
        [InlineData(SubscriptionPlanType.Fidelizado, 6)]
        public void Constructor_WhenPlanTypeIsProvided_ShouldCalculateCorrectMonths(SubscriptionPlanType planType, int expectedMonths)
        {

            var subscription = new Subscription(
                customerName: "Paulo Morgado",
                email: "paulo@test.com",
                amount: 100m,
                currency: "EUR",
                planType: planType
            );

            subscription.EndDate.Should().BeCloseTo(DateTime.UtcNow.AddMonths(expectedMonths), precision: TimeSpan.FromSeconds(2));
        }


        [Fact]
        public void Cancel_WhenSubscriptionIsActive_ShouldSetStatusToCanceled()
        {
            var subscription = new Subscription(
                customerName: "Paulo Morgado",
                email: "paulo@test.com",
                amount: 100m,
                currency: "EUR",
                planType: SubscriptionPlanType.Mensal
            );

            subscription.Activate();
            subscription.Cancel();


            subscription.Status.Should().Be(SubscriptionStatus.Cancelada);
        }

        [Fact]
        public void Cancel_WhenSubscriptionIsAlreadyCanceled_ShouldThrowInvalidOperationException()
        {
            var subscription = new Subscription("Paulo", "paulo@test.com", 100m, "EUR", SubscriptionPlanType.Mensal);

            subscription.Cancel();
            Action act = () => subscription.Cancel();

            act.Should().Throw<InvalidOperationException>().WithMessage("A subscrição já se encontra cancelada.");
        }

        [Fact]
        public void ApplyDiscount_WhenSubscriptionIsActiveAndDiscountIsValid_ShouldReduceAmount()
        {
            var subscription = new Subscription("Paulo", "paulo@test.com", 100m, "EUR", SubscriptionPlanType.Mensal);
            subscription.Activate();

            subscription.ApplyDiscount(20m);

            subscription.Amount.Should().Be(80m);
        }

        [Fact]
        public void ApplyDiscount_WhenDiscountIsEqualOrGreaterThanAmount_ShouldThrowInvalidOperationException()
        {
            var subscription = new Subscription("Paulo", "paulo@test.com", 100m, "EUR", SubscriptionPlanType.Mensal);

            subscription.Activate();

            Action act = () => subscription.ApplyDiscount(100m);

            act.Should().Throw<InvalidOperationException>().WithMessage("O desconto não pode ser igual ou superior ao valor da subscrição.");
        }

        [Fact]
        public void Expire_WhenSubscriptionEndDateIsInFuture_ShouldThrowInvalidOperationException()
        {
            var subscription = new Subscription("Paulo", "paulo@test.com", 100m, "EUR", SubscriptionPlanType.Mensal);
            subscription.Activate();

            Action act = () => subscription.Expire();

            act.Should().Throw<InvalidOperationException>().WithMessage("A subscrição ainda se encontra dentro do periodo de validade.");

        }


    }
}
