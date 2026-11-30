using CoHome.Business.Validation;
using CoHome.DataAccess.Repositories;
using CoHome.Entities;
using CoHome.Entities.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CoHome.Business.Services;

/// <summary>
/// Sakinler arası para transferleri (borç ödemeleri). Transferi parayı alan kişi onaylar.
/// </summary>
public class PaymentService : ServiceBase
{
    private readonly Func<DateTime> _now;

    public PaymentService(IUnitOfWork unitOfWork, Func<DateTime>? now = null) : base(unitOfWork)
    {
        _now = now ?? (() => DateTime.Now);
    }

    /// <summary>Giriş yapan sakin başka bir sakine para gönderdiğini kaydeder.</summary>
    public async Task<Payment> CreatePaymentAsync(int actorUserId, int toUserId, decimal amount, string? note = null, DateTime? date = null)
    {
        var sender = await GetActiveUserAsync(actorUserId);
        Guard.Positive(amount, nameof(amount), "Tutar");

        if (toUserId == sender.Id)
            throw new ValidationException("Kendinize transfer yapamazsınız.", nameof(toUserId));

        var receiver = await GetActiveUserAsync(toUserId);
        EnsureSameHouse(sender, receiver.HouseId);

        var paymentDate = (date ?? _now()).Date;
        if (paymentDate > _now().Date)
            throw new ValidationException("Transfer tarihi ileri bir tarih olamaz.", nameof(date));

        var payment = new Payment
        {
            HouseId = sender.HouseId,
            FromUserId = sender.Id,
            ToUserId = receiver.Id,
            Amount = Math.Round(amount, 2),
            Date = paymentDate,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            IsConfirmed = false
        };

        UnitOfWork.Repository<Payment>().Add(payment);
        await UnitOfWork.SaveChangesAsync();
        return payment;
    }

    /// <summary>Parayı alan kişi transferi onaylar.</summary>
    public async Task ConfirmPaymentAsync(int actorUserId, int paymentId)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        var payment = await GetPaymentAsync(paymentId);

        if (payment.ToUserId != actor.Id)
            throw new AuthorizationException("Transferi yalnızca parayı alan kişi onaylayabilir.");

        payment.IsConfirmed = true;
        await UnitOfWork.SaveChangesAsync();
    }

    /// <summary>Onaylanmamış bir transferi gönderen kişi geri alabilir.</summary>
    public async Task CancelPaymentAsync(int actorUserId, int paymentId)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        var payment = await GetPaymentAsync(paymentId);

        if (payment.FromUserId != actor.Id)
            throw new AuthorizationException("Transferi yalnızca gönderen kişi iptal edebilir.");

        if (payment.IsConfirmed)
            throw new ValidationException("Onaylanmış bir transfer iptal edilemez.");

        UnitOfWork.Repository<Payment>().Remove(payment);
        await UnitOfWork.SaveChangesAsync();
    }

    public async Task<List<Payment>> GetPaymentsAsync(int actorUserId)
    {
        var actor = await GetActiveUserAsync(actorUserId);

        return await UnitOfWork.Repository<Payment>().Query()
            .Include(p => p.FromUser)
            .Include(p => p.ToUser)
            .Where(p => p.HouseId == actor.HouseId)
            .OrderByDescending(p => p.Date).ThenByDescending(p => p.Id)
            .ToListAsync();
    }

    private async Task<Payment> GetPaymentAsync(int paymentId) =>
        await UnitOfWork.Repository<Payment>().GetByIdAsync(paymentId) ?? throw new NotFoundException("Transfer", paymentId);
}
