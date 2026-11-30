using CoHome.Business.Security;
using CoHome.Business.Validation;
using CoHome.DataAccess.Repositories;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CoHome.Business.Services;

/// <summary>
/// Ev bilgileri, odalar ve sakinlerin yönetimi. Değişiklik yapan işlemler yalnızca ev yöneticisine açıktır.
/// </summary>
public class HouseService : ServiceBase
{
    public HouseService(IUnitOfWork unitOfWork) : base(unitOfWork)
    {
    }

    public async Task<House> GetHouseAsync(int actorUserId)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        return await UnitOfWork.Repository<House>().GetByIdAsync(actor.HouseId)
               ?? throw new NotFoundException("Ev", actor.HouseId);
    }

    public async Task UpdateHouseAsync(int actorUserId, string name, string? address)
    {
        var house = await GetHouseForAdminAsync(actorUserId);

        house.Name = Guard.NotEmpty(name, nameof(name), "Ev adı", 100);
        house.Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();

        await UnitOfWork.SaveChangesAsync();
    }

    /// <summary>Eski kod paylaşıldıysa ve artık geçersiz olsun isteniyorsa yeni kod üretir.</summary>
    public async Task<string> RegenerateInviteCodeAsync(int actorUserId)
    {
        var house = await GetHouseForAdminAsync(actorUserId);

        house.InviteCode = await InviteCodeGenerator.GenerateUniqueAsync(UnitOfWork.Repository<House>());
        await UnitOfWork.SaveChangesAsync();

        return house.InviteCode;
    }

    // ---------- Odalar ----------

    public async Task<List<Room>> GetRoomsAsync(int actorUserId)
    {
        var actor = await GetActiveUserAsync(actorUserId);

        return await UnitOfWork.Repository<Room>().Query()
            .Include(r => r.Users.Where(u => u.IsActive))
            .Where(r => r.HouseId == actor.HouseId)
            .OrderBy(r => r.Name)
            .ToListAsync();
    }

    public async Task<Room> AddRoomAsync(int actorUserId, string name, int capacity)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var roomName = Guard.NotEmpty(name, nameof(name), "Oda adı", 50);
        ValidateCapacity(capacity);

        var rooms = UnitOfWork.Repository<Room>();
        if (await rooms.AnyAsync(r => r.HouseId == admin.HouseId && r.Name == roomName))
            throw new ValidationException("Bu isimde bir oda zaten var.", nameof(name));

        var room = new Room { HouseId = admin.HouseId, Name = roomName, Capacity = capacity };
        rooms.Add(room);
        await UnitOfWork.SaveChangesAsync();
        return room;
    }

    public async Task UpdateRoomAsync(int actorUserId, int roomId, string name, int capacity)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var room = await GetRoomAsync(roomId);
        EnsureSameHouse(admin, room.HouseId);

        ValidateCapacity(capacity);
        var residentCount = await CountResidentsAsync(roomId);
        if (capacity < residentCount)
            throw new ValidationException($"Odada {residentCount} kişi kalıyor, kapasite bundan az olamaz.", nameof(capacity));

        room.Name = Guard.NotEmpty(name, nameof(name), "Oda adı", 50);
        room.Capacity = capacity;
        await UnitOfWork.SaveChangesAsync();
    }

    public async Task DeleteRoomAsync(int actorUserId, int roomId)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var room = await GetRoomAsync(roomId);
        EnsureSameHouse(admin, room.HouseId);

        if (await UnitOfWork.Repository<User>().AnyAsync(u => u.RoomId == roomId))
            throw new ValidationException("İçinde sakin kayıtlı olan oda silinemez. Önce sakinleri başka odaya taşıyın.");

        UnitOfWork.Repository<Room>().Remove(room);
        await UnitOfWork.SaveChangesAsync();
    }

    // ---------- Sakinler ----------

    public async Task<List<User>> GetResidentsAsync(int actorUserId, bool includeInactive = false)
    {
        var actor = await GetActiveUserAsync(actorUserId);

        return await UnitOfWork.Repository<User>().Query()
            .Include(u => u.Room)
            .Where(u => u.HouseId == actor.HouseId && (includeInactive || u.IsActive))
            .OrderBy(u => u.FullName)
            .ToListAsync();
    }

    /// <summary>Sakini bir odaya yerleştirir. roomId null ise sakin odasız kalır.</summary>
    public async Task AssignRoomAsync(int actorUserId, int residentId, int? roomId)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var resident = await GetResidentInHouseAsync(admin, residentId);

        if (roomId.HasValue)
        {
            var room = await GetRoomAsync(roomId.Value);
            EnsureSameHouse(admin, room.HouseId);

            var occupied = await CountResidentsAsync(room.Id, exceptUserId: resident.Id);
            if (occupied >= room.Capacity)
                throw new ValidationException($"{room.Name} dolu (kapasite: {room.Capacity}).");
        }

        resident.RoomId = roomId;
        await UnitOfWork.SaveChangesAsync();
    }

    public async Task ChangeRoleAsync(int actorUserId, int residentId, UserRole newRole)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var resident = await GetResidentInHouseAsync(admin, residentId);

        if (resident.Role == UserRole.HouseAdmin && newRole != UserRole.HouseAdmin)
            await EnsureNotLastAdminAsync(resident);

        resident.Role = newRole;
        await UnitOfWork.SaveChangesAsync();
    }

    /// <summary>
    /// Sakini pasife alır. Kayıt silinmez; geçmiş giderler ve görevler bozulmadan kalır.
    /// </summary>
    public async Task DeactivateResidentAsync(int actorUserId, int residentId)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var resident = await GetResidentInHouseAsync(admin, residentId);

        if (resident.IsAdmin)
            await EnsureNotLastAdminAsync(resident);

        resident.IsActive = false;
        resident.RoomId = null;
        await UnitOfWork.SaveChangesAsync();
    }

    public async Task ReactivateResidentAsync(int actorUserId, int residentId)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var resident = await GetResidentInHouseAsync(admin, residentId);

        resident.IsActive = true;
        await UnitOfWork.SaveChangesAsync();
    }

    // ---------- Yardımcılar ----------

    private async Task<House> GetHouseForAdminAsync(int actorUserId)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        return await UnitOfWork.Repository<House>().GetByIdAsync(admin.HouseId)
               ?? throw new NotFoundException("Ev", admin.HouseId);
    }

    private async Task<Room> GetRoomAsync(int roomId) =>
        await UnitOfWork.Repository<Room>().GetByIdAsync(roomId) ?? throw new NotFoundException("Oda", roomId);

    private async Task<User> GetResidentInHouseAsync(User admin, int residentId)
    {
        var resident = await UnitOfWork.Repository<User>().GetByIdAsync(residentId)
                       ?? throw new NotFoundException("Sakin", residentId);
        EnsureSameHouse(admin, resident.HouseId);
        return resident;
    }

    private Task<int> CountResidentsAsync(int roomId, int? exceptUserId = null) =>
        UnitOfWork.Repository<User>().CountAsync(u => u.RoomId == roomId && u.IsActive && u.Id != exceptUserId);

    private async Task EnsureNotLastAdminAsync(User admin)
    {
        var otherAdmins = await UnitOfWork.Repository<User>().CountAsync(u =>
            u.HouseId == admin.HouseId && u.Role == UserRole.HouseAdmin && u.IsActive && u.Id != admin.Id);

        if (otherAdmins == 0)
            throw new ValidationException("Evde en az bir ev yöneticisi kalmalıdır. Önce başka bir sakini yönetici yapın.");
    }

    private static void ValidateCapacity(int capacity)
    {
        if (capacity is < 1 or > 4)
            throw new ValidationException("Oda kapasitesi 1 ile 4 arasında olmalıdır.", nameof(capacity));
    }
}
