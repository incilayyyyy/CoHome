using CoHome.Business.Services;
using CoHome.Entities.Exceptions;
using CoHome.Tests.TestInfrastructure;

namespace CoHome.Tests.Services;

public class PaymentServiceTests : IDisposable
{
    private static readonly DateTime Today = new(2026, 12, 1);
    private readonly TestDatabase _db = new();

    private PaymentService CreateService() => new(_db.CreateUnitOfWork(), () => Today);

    [Fact]
    public async Task CreatePayment_StartsUnconfirmed_RecipientConfirms()
    {
        var payment = await CreateService().CreatePaymentAsync(TestDatabase.Can, TestDatabase.Ayse, 150m, "Fatura payım");
        Assert.False(payment.IsConfirmed);

        await CreateService().ConfirmPaymentAsync(TestDatabase.Ayse, payment.Id);

        var payments = await CreateService().GetPaymentsAsync(TestDatabase.Can);
        Assert.True(payments.Single(p => p.Id == payment.Id).IsConfirmed);
    }

    [Fact]
    public async Task OnlyRecipient_CanConfirm()
    {
        var payment = await CreateService().CreatePaymentAsync(TestDatabase.Can, TestDatabase.Ayse, 150m);

        await Assert.ThrowsAsync<AuthorizationException>(() => CreateService().ConfirmPaymentAsync(TestDatabase.Can, payment.Id));
    }

    [Fact]
    public async Task PaymentToSelf_Throws()
    {
        await Assert.ThrowsAsync<ValidationException>(() => CreateService().CreatePaymentAsync(TestDatabase.Can, TestDatabase.Can, 50m));
    }

    [Fact]
    public async Task ConfirmedPayment_CannotBeCancelled()
    {
        // Demo verideki 1 numaralı transfer (Deniz → Ayşe) onaylı.
        await Assert.ThrowsAsync<ValidationException>(() => CreateService().CancelPaymentAsync(TestDatabase.Deniz, 1));
    }

    [Fact]
    public async Task Sender_CanCancelUnconfirmedPayment()
    {
        var payment = await CreateService().CreatePaymentAsync(TestDatabase.Burak, TestDatabase.Ayse, 80m);

        await CreateService().CancelPaymentAsync(TestDatabase.Burak, payment.Id);

        var payments = await CreateService().GetPaymentsAsync(TestDatabase.Burak);
        Assert.DoesNotContain(payments, p => p.Id == payment.Id);
    }

    public void Dispose() => _db.Dispose();
}
