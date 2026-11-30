using CoHome.Business.Services;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;
using CoHome.Tests.TestInfrastructure;

namespace CoHome.Tests.Services;

public class HouseServiceTests : IDisposable
{
    private readonly TestDatabase _db = new();

    private HouseService CreateService() => new(_db.CreateUnitOfWork());

    [Fact]
    public async Task Resident_CannotAddRoom()
    {
        await Assert.ThrowsAsync<AuthorizationException>(() =>
            CreateService().AddRoomAsync(TestDatabase.Burak, "Çatı katı", 1));
    }

    [Fact]
    public async Task Admin_AddsRoom()
    {
        var room = await CreateService().AddRoomAsync(TestDatabase.Ayse, "Çatı katı", 1);

        var rooms = await CreateService().GetRoomsAsync(TestDatabase.Burak);
        Assert.Contains(rooms, r => r.Id == room.Id);
    }

    [Fact]
    public async Task AssignRoom_FullRoom_Throws()
    {
        // "Büyük oda" (Id 1) kapasitesi 2 ve Ayşe ile Burak orada kalıyor.
        await Assert.ThrowsAsync<ValidationException>(() =>
            CreateService().AssignRoomAsync(TestDatabase.Ayse, TestDatabase.Can, 1));
    }

    [Fact]
    public async Task DeleteRoom_WithResidents_Throws()
    {
        await Assert.ThrowsAsync<ValidationException>(() => CreateService().DeleteRoomAsync(TestDatabase.Ayse, 2));
    }

    [Fact]
    public async Task LastAdmin_CannotBeDemoted()
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            CreateService().ChangeRoleAsync(TestDatabase.Ayse, TestDatabase.Ayse, UserRole.Resident));
    }

    [Fact]
    public async Task Admin_CanStepDown_AfterPromotingSomeoneElse()
    {
        await CreateService().ChangeRoleAsync(TestDatabase.Ayse, TestDatabase.Burak, UserRole.HouseAdmin);
        await CreateService().ChangeRoleAsync(TestDatabase.Ayse, TestDatabase.Ayse, UserRole.Resident);

        var residents = await CreateService().GetResidentsAsync(TestDatabase.Burak);
        Assert.Equal(UserRole.Resident, residents.Single(u => u.Id == TestDatabase.Ayse).Role);
    }

    [Fact]
    public async Task DeactivateResident_HidesFromListAndFreesRoom()
    {
        await CreateService().DeactivateResidentAsync(TestDatabase.Ayse, TestDatabase.Deniz);

        var active = await CreateService().GetResidentsAsync(TestDatabase.Ayse);
        var all = await CreateService().GetResidentsAsync(TestDatabase.Ayse, includeInactive: true);
        Assert.DoesNotContain(active, u => u.Id == TestDatabase.Deniz);
        Assert.Null(all.Single(u => u.Id == TestDatabase.Deniz).RoomId);
    }

    [Fact]
    public async Task RegenerateInviteCode_ChangesCode()
    {
        var newCode = await CreateService().RegenerateInviteCodeAsync(TestDatabase.Ayse);

        Assert.NotEqual("MODA26", newCode);
        Assert.Equal(6, newCode.Length);
    }

    public void Dispose() => _db.Dispose();
}
