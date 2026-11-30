using CoHome.Entities;
using CoHome.Entities.Enums;
using Microsoft.EntityFrameworkCore;

namespace CoHome.DataAccess.Seed;

/// <summary>
/// Demo ve test için 4 kişilik örnek bir öğrenci evi.
/// Veriler migration ile veritabanına yazılır (HasData). Tarihler sabittir;
/// DateTime.Now kullanılsaydı her yeni migration'da veri "değişmiş" sayılırdı.
/// </summary>
public static class DemoDataSeeder
{
    /// <summary>Tüm demo hesaplarının şifresi: Demo123! (BCrypt özeti)</summary>
    private const string DemoPasswordHash = "$2a$11$FjYAtQsNcK4Wct9euus73.hmq3UVaO6vogXNg9WgHPSIfo0YVR1YK";

    private static readonly DateTime Created = new(2026, 11, 1, 10, 0, 0);

    public static void Seed(ModelBuilder modelBuilder)
    {
        SeedHouse(modelBuilder);
        SeedExpenses(modelBuilder);
        SeedTasks(modelBuilder);
        SeedInventory(modelBuilder);
        SeedPosts(modelBuilder);
    }

    private static void SeedHouse(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<House>().HasData(new House
        {
            Id = 1,
            Name = "Moda Öğrenci Evi",
            Address = "Caferağa Mah. Moda Cad. No:12 Kadıköy/İstanbul",
            InviteCode = "MODA26",
            Currency = "TRY",
            CreatedAt = Created
        });

        modelBuilder.Entity<Room>().HasData(
            new Room { Id = 1, HouseId = 1, Name = "Büyük oda", Capacity = 2, CreatedAt = Created },
            new Room { Id = 2, HouseId = 1, Name = "Balkonlu oda", Capacity = 1, CreatedAt = Created },
            new Room { Id = 3, HouseId = 1, Name = "Küçük oda", Capacity = 1, CreatedAt = Created });

        modelBuilder.Entity<User>().HasData(
            NewUser(1, "Ayşe Yılmaz", "ayse@cohome.demo", UserRole.HouseAdmin, roomId: 1),
            NewUser(2, "Burak Demir", "burak@cohome.demo", UserRole.Resident, roomId: 1),
            NewUser(3, "Can Kaya", "can@cohome.demo", UserRole.Resident, roomId: 2),
            NewUser(4, "Deniz Arslan", "deniz@cohome.demo", UserRole.Resident, roomId: 3));

        modelBuilder.Entity<Availability>().HasData(
            new Availability
            {
                Id = 1, UserId = 3, Type = AvailabilityType.ExamWeek,
                StartDate = new DateTime(2026, 12, 7), EndDate = new DateTime(2026, 12, 13),
                Note = "Final haftası", CreatedAt = Created
            },
            new Availability
            {
                Id = 2, UserId = 4, Type = AvailabilityType.Away,
                StartDate = new DateTime(2026, 12, 19), EndDate = new DateTime(2026, 12, 21),
                Note = "Ailemin yanına gidiyorum", CreatedAt = Created
            });
    }

    private static User NewUser(int id, string fullName, string email, UserRole role, int roomId) => new()
    {
        Id = id,
        HouseId = 1,
        RoomId = roomId,
        FullName = fullName,
        Email = email,
        PasswordHash = DemoPasswordHash,
        Role = role,
        JoinedAt = new DateTime(2026, 9, 15),
        IsActive = true,
        CreatedAt = Created
    };

    private static void SeedExpenses(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ExpenseCategory>().HasData(
            new ExpenseCategory { Id = 1, HouseId = 1, Name = "Market", DefaultShared = true, CreatedAt = Created },
            new ExpenseCategory { Id = 2, HouseId = 1, Name = "Faturalar", DefaultShared = true, CreatedAt = Created },
            new ExpenseCategory { Id = 3, HouseId = 1, Name = "Kira", DefaultShared = true, CreatedAt = Created },
            new ExpenseCategory { Id = 4, HouseId = 1, Name = "Temizlik", DefaultShared = true, CreatedAt = Created },
            new ExpenseCategory { Id = 5, HouseId = 1, Name = "Kişisel", DefaultShared = false, CreatedAt = Created });

        // Expense'in TotalAmount'u private set olduğu için anonim nesneyle veriliyor.
        modelBuilder.Entity<Expense>().HasData(
            new { Id = 1, HouseId = 1, PaidByUserId = 1, CategoryId = 2, Title = "Elektrik faturası (Kasım)",
                  TotalAmount = 800m, Date = new DateTime(2026, 11, 10), SplitMethod = SplitMethod.Equal, CreatedAt = Created },
            new { Id = 2, HouseId = 1, PaidByUserId = 2, CategoryId = 1, Title = "Haftalık market",
                  TotalAmount = 480m, Date = new DateTime(2026, 11, 14), SplitMethod = SplitMethod.Equal, CreatedAt = Created },
            new { Id = 3, HouseId = 1, PaidByUserId = 3, CategoryId = 2, Title = "İnternet faturası (Kasım)",
                  TotalAmount = 400m, Date = new DateTime(2026, 11, 18), SplitMethod = SplitMethod.Equal, CreatedAt = Created },
            new { Id = 4, HouseId = 1, PaidByUserId = 1, CategoryId = 4, Title = "Temizlik malzemeleri",
                  TotalAmount = 260m, Date = new DateTime(2026, 11, 22), SplitMethod = SplitMethod.Itemized, CreatedAt = Created });

        // 4 numaralı gider kalem bazlı: çikolata Ayşe'nin kişisel kalemi.
        modelBuilder.Entity<ExpenseItem>().HasData(
            new { Id = 1, ExpenseId = 4, Name = "Bulaşık deterjanı", Quantity = 2m, UnitPrice = 65m, Amount = 130m, IsShared = true, CreatedAt = Created },
            new { Id = 2, ExpenseId = 4, Name = "Çamaşır suyu", Quantity = 2m, UnitPrice = 35m, Amount = 70m, IsShared = true, CreatedAt = Created },
            new { Id = 3, ExpenseId = 4, Name = "Çikolata", Quantity = 3m, UnitPrice = 20m, Amount = 60m, IsShared = false, OwnerUserId = (int?)1, CreatedAt = Created });

        var shareId = 1;
        var shares = new List<ExpenseShare>();
        foreach (var (expenseId, amount) in new[] { (1, 200m), (2, 120m), (3, 100m) })
        {
            for (var userId = 1; userId <= 4; userId++)
                shares.Add(new ExpenseShare { Id = shareId++, ExpenseId = expenseId, UserId = userId, ShareAmount = amount, CreatedAt = Created });
        }

        // Ortak kalemler (200 TL) dörde bölünür, çikolata (60 TL) yalnızca Ayşe'ye yazılır.
        shares.Add(new ExpenseShare { Id = shareId++, ExpenseId = 4, UserId = 1, ShareAmount = 110m, CreatedAt = Created });
        for (var userId = 2; userId <= 4; userId++)
            shares.Add(new ExpenseShare { Id = shareId++, ExpenseId = 4, UserId = userId, ShareAmount = 50m, CreatedAt = Created });

        modelBuilder.Entity<ExpenseShare>().HasData(shares);

        modelBuilder.Entity<Payment>().HasData(new Payment
        {
            Id = 1, HouseId = 1, FromUserId = 4, ToUserId = 1, Amount = 200m,
            Date = new DateTime(2026, 11, 20), Note = "Elektrik payım", IsConfirmed = true, CreatedAt = Created
        });
    }

    private static void SeedTasks(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TaskTemplate>().HasData(
            new TaskTemplate { Id = 1, HouseId = 1, Name = "Banyo temizliği", Difficulty = 4, EstimatedMinutes = 45, RecurrenceDays = 7, CreatedAt = Created },
            new TaskTemplate { Id = 2, HouseId = 1, Name = "Mutfak temizliği", Difficulty = 3, EstimatedMinutes = 30, RecurrenceDays = 7, CreatedAt = Created },
            new TaskTemplate { Id = 3, HouseId = 1, Name = "Çöpleri çıkarma", Difficulty = 1, EstimatedMinutes = 10, RecurrenceDays = 2, CreatedAt = Created },
            new TaskTemplate { Id = 4, HouseId = 1, Name = "Salonu süpürme", Difficulty = 2, EstimatedMinutes = 20, RecurrenceDays = 7, CreatedAt = Created });

        modelBuilder.Entity<TaskAssignment>().HasData(
            // Geçen hafta (tamamlanan ve geciken görevler)
            new TaskAssignment { Id = 1, TaskTemplateId = 1, AssignedUserId = 2, DueDate = new DateTime(2026, 11, 22), Status = AssignmentStatus.Done, CompletedAt = new DateTime(2026, 11, 22, 18, 0, 0), CreatedAt = Created },
            new TaskAssignment { Id = 2, TaskTemplateId = 2, AssignedUserId = 3, DueDate = new DateTime(2026, 11, 22), Status = AssignmentStatus.Late, CompletedAt = new DateTime(2026, 11, 24, 21, 0, 0), CreatedAt = Created },
            new TaskAssignment { Id = 3, TaskTemplateId = 4, AssignedUserId = 4, DueDate = new DateTime(2026, 11, 23), Status = AssignmentStatus.Done, CompletedAt = new DateTime(2026, 11, 23, 12, 0, 0), CreatedAt = Created },
            new TaskAssignment { Id = 4, TaskTemplateId = 3, AssignedUserId = 1, DueDate = new DateTime(2026, 11, 24), Status = AssignmentStatus.Done, CompletedAt = new DateTime(2026, 11, 24, 9, 0, 0), CreatedAt = Created },
            // Bu hafta (planlanan görevler)
            new TaskAssignment { Id = 5, TaskTemplateId = 1, AssignedUserId = 3, DueDate = new DateTime(2026, 12, 6), CreatedAt = Created },
            new TaskAssignment { Id = 6, TaskTemplateId = 2, AssignedUserId = 4, DueDate = new DateTime(2026, 12, 6), CreatedAt = Created },
            new TaskAssignment { Id = 7, TaskTemplateId = 4, AssignedUserId = 1, DueDate = new DateTime(2026, 12, 5), CreatedAt = Created },
            new TaskAssignment { Id = 8, TaskTemplateId = 3, AssignedUserId = 2, DueDate = new DateTime(2026, 12, 2), CreatedAt = Created });
    }

    private static void SeedInventory(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InventoryItem>().HasData(
            new InventoryItem { Id = 1, HouseId = 1, Name = "Tuvalet kağıdı", Unit = "rulo", Quantity = 6, MinQuantity = 8, CreatedAt = Created },
            new InventoryItem { Id = 2, HouseId = 1, Name = "Bulaşık deterjanı", Unit = "şişe", Quantity = 2, MinQuantity = 1, CreatedAt = Created },
            new InventoryItem { Id = 3, HouseId = 1, Name = "Çöp poşeti", Unit = "paket", Quantity = 1, MinQuantity = 1, CreatedAt = Created },
            new InventoryItem { Id = 4, HouseId = 1, Name = "Çamaşır deterjanı", Unit = "kg", Quantity = 3, MinQuantity = 1, CreatedAt = Created });

        modelBuilder.Entity<ShoppingItem>().HasData(
            new ShoppingItem { Id = 1, HouseId = 1, InventoryItemId = 1, Name = "Tuvalet kağıdı", Quantity = 12, RequestedByUserId = 2, Status = ShoppingStatus.Requested, CreatedAt = Created },
            new ShoppingItem { Id = 2, HouseId = 1, Name = "Süt", Quantity = 2, RequestedByUserId = 4, Status = ShoppingStatus.Requested, CreatedAt = Created });
    }

    private static void SeedPosts(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Announcement>().HasData(new Announcement
        {
            Id = 1, HouseId = 1, AuthorUserId = 1, Title = "Pazar ev toplantısı",
            Body = "Pazar 20:00'de salonda kısa bir toplantı yapalım: aralık görev planı ve fatura bölüşümü.",
            Status = PostStatus.Open, CreatedAt = new DateTime(2026, 11, 25, 19, 0, 0)
        });

        modelBuilder.Entity<MaintenanceRequest>().HasData(new MaintenanceRequest
        {
            Id = 2, HouseId = 1, AuthorUserId = 3, Title = "Banyo musluğu damlatıyor",
            Body = "Lavabo musluğu gece boyunca damlatıyor, conta değişmesi gerekebilir.",
            Priority = Priority.High, Status = PostStatus.InProgress, CreatedAt = new DateTime(2026, 11, 26, 8, 30, 0)
        });

        modelBuilder.Entity<Complaint>().HasData(new Complaint
        {
            Id = 3, HouseId = 1, AuthorUserId = 4, Title = "Bulaşıklar birikiyor",
            Body = "Son iki haftadır mutfakta bulaşıklar birkaç gün bekliyor. Mutfak temizliğini hep aynı kişiler yapıyor gibi hissediyorum.",
            Status = PostStatus.Open, CreatedAt = new DateTime(2026, 11, 27, 22, 15, 0)
        });
    }
}
