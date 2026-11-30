using CoHome.DataAccess.Repositories;
using CoHome.Entities;
using CoHome.Entities.Exceptions;

namespace CoHome.Business.Services;

/// <summary>
/// Servislerin ortak taban sınıfı: veri erişimi ve sık kullanılan yetki kontrolleri burada.
/// </summary>
public abstract class ServiceBase
{
    protected readonly IUnitOfWork UnitOfWork;

    protected ServiceBase(IUnitOfWork unitOfWork)
    {
        UnitOfWork = unitOfWork;
    }

    /// <summary>Kullanıcıyı getirir; yoksa ya da pasifse hata fırlatır.</summary>
    protected async Task<User> GetActiveUserAsync(int userId)
    {
        var user = await UnitOfWork.Repository<User>().GetByIdAsync(userId)
                   ?? throw new NotFoundException("Kullanıcı", userId);

        if (!user.IsActive)
            throw new AuthorizationException("Bu hesap pasif durumda.");

        return user;
    }

    /// <summary>İşlemi yapan kişinin ev yöneticisi olduğunu doğrular.</summary>
    protected async Task<User> EnsureAdminAsync(int actorUserId)
    {
        var actor = await GetActiveUserAsync(actorUserId);

        if (!actor.IsAdmin)
            throw new AuthorizationException("Bu işlemi yalnızca ev yöneticisi yapabilir.");

        return actor;
    }

    /// <summary>İki kaydın aynı eve ait olduğunu doğrular; başka evin verisine erişimi engeller.</summary>
    protected static void EnsureSameHouse(User actor, int houseId)
    {
        if (actor.HouseId != houseId)
            throw new AuthorizationException("Başka bir evin verisine erişemezsiniz.");
    }
}
