using CoHome.AI.Receipts;
using CoHome.Business.Models;
using CoHome.DataAccess.Repositories;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;

namespace CoHome.Business.Services;

/// <summary>
/// Fiş fotoğrafından gider oluşturma akışı:
/// 1) ReadAsync: görsel kaydedilir, yapay zeka kalemleri okur, fiş "Bekliyor" durumunda saklanır.
/// 2) Kullanıcı ekranda kalemleri düzeltir.
/// 3) ConfirmAsync: kalem bazlı gider oluşur, stok güncellenir, alışveriş listesindeki karşılıklar "alındı" olur.
/// </summary>
public class ReceiptService : ServiceBase
{
    private readonly ExpenseService _expenseService;
    private readonly IReceiptReader _reader;
    private readonly string _storageFolder;
    private readonly Func<DateTime> _now;

    /// <param name="storageFolder">Fiş görsellerinin kaydedileceği klasör (repo dışında, ör. %LocalAppData%\CoHome\receipts).</param>
    public ReceiptService(IUnitOfWork unitOfWork, ExpenseService expenseService, IReceiptReader reader,
        string storageFolder, Func<DateTime>? now = null) : base(unitOfWork)
    {
        _expenseService = expenseService;
        _reader = reader;
        _storageFolder = storageFolder;
        _now = now ?? (() => DateTime.Now);
    }

    public static string DefaultStorageFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CoHome", "receipts");

    /// <summary>
    /// Fişi kaydeder ve yapay zekaya okutur. Yapay zekaya ulaşılamazsa fiş yine kaydedilir ve
    /// AiServiceException fırlatılır; arayüz kullanıcıyı elle girişe yönlendirir.
    /// </summary>
    public async Task<(Receipt Receipt, ReceiptReadResult Result)> ReadAsync(int actorUserId, byte[] image, string mimeType,
        CancellationToken cancellationToken = default)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        if (image is not { Length: > 0 })
            throw new ValidationException("Fiş görseli seçilmedi.");

        var receipt = new Receipt
        {
            HouseId = actor.HouseId,
            UploadedByUserId = actor.Id,
            ImagePath = await SaveImageAsync(image, mimeType, cancellationToken),
            Status = ReceiptStatus.Pending
        };
        UnitOfWork.Repository<Receipt>().Add(receipt);
        await UnitOfWork.SaveChangesAsync();

        var categories = (await UnitOfWork.Repository<ExpenseCategory>().FindAsync(c => c.HouseId == actor.HouseId))
            .Select(c => c.Name).ToList();
        var inventory = (await UnitOfWork.Repository<InventoryItem>().FindAsync(i => i.HouseId == actor.HouseId))
            .Select(i => i.Name).ToList();

        var result = await _reader.ReadAsync(image, mimeType, categories, inventory, cancellationToken);

        receipt.StoreName = result.StoreName;
        receipt.ReceiptDate = result.Date;
        receipt.DetectedTotal = result.Total;
        receipt.RawAiJson = result.RawJson;
        await UnitOfWork.SaveChangesAsync();

        return (receipt, result);
    }

    public async Task<Expense> ConfirmAsync(int actorUserId, int receiptId, ConfirmReceiptRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var actor = await GetActiveUserAsync(actorUserId);
        var receipt = await GetPendingReceiptAsync(actor, receiptId);

        // Gider, fişi yükleyen kişi tarafından ödenmiş sayılır ve kalem bazlı bölünür.
        var expense = await _expenseService.CreateExpenseAsync(actor.Id, new CreateExpenseRequest
        {
            PaidByUserId = receipt.UploadedByUserId,
            CategoryId = request.CategoryId,
            Title = string.IsNullOrWhiteSpace(request.Title) ? receipt.StoreName ?? "Fiş" : request.Title,
            Date = request.Date,
            SplitMethod = SplitMethod.Itemized,
            ParticipantIds = request.ParticipantIds,
            Items = request.Items,
            ReceiptId = receipt.Id
        });

        receipt.Status = ReceiptStatus.Confirmed;

        if (request.InventoryIncrements.Count > 0)
        {
            var ids = request.InventoryIncrements.Keys.ToList();
            var items = await UnitOfWork.Repository<InventoryItem>().FindAsync(i => ids.Contains(i.Id) && i.HouseId == actor.HouseId);
            foreach (var item in items)
                item.Quantity += Math.Max(0, request.InventoryIncrements[item.Id]);

            // Alışveriş listesinde bu ürünler bekliyorsa "alındı" yapılır.
            var shopping = await UnitOfWork.Repository<ShoppingItem>().FindAsync(s =>
                s.HouseId == actor.HouseId && s.Status == ShoppingStatus.Requested
                && s.InventoryItemId != null && ids.Contains(s.InventoryItemId.Value));
            foreach (var line in shopping)
            {
                line.Status = ShoppingStatus.Bought;
                line.BoughtByUserId = receipt.UploadedByUserId;
                line.BoughtAt = _now();
                line.ExpenseId = expense.Id;
            }
        }

        await UnitOfWork.SaveChangesAsync();
        return expense;
    }

    public async Task RejectAsync(int actorUserId, int receiptId)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        var receipt = await GetPendingReceiptAsync(actor, receiptId);

        receipt.Status = ReceiptStatus.Rejected;
        await UnitOfWork.SaveChangesAsync();
    }

    private async Task<Receipt> GetPendingReceiptAsync(User actor, int receiptId)
    {
        var receipt = await UnitOfWork.Repository<Receipt>().GetByIdAsync(receiptId)
                      ?? throw new NotFoundException("Fiş", receiptId);
        EnsureSameHouse(actor, receipt.HouseId);

        if (receipt.UploadedByUserId != actor.Id && !actor.IsAdmin)
            throw new AuthorizationException("Fişi yalnızca yükleyen kişi ya da ev yöneticisi onaylayabilir.");

        if (receipt.Status != ReceiptStatus.Pending)
            throw new ValidationException("Bu fiş zaten onaylanmış ya da reddedilmiş.");

        return receipt;
    }

    private async Task<string> SaveImageAsync(byte[] image, string mimeType, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_storageFolder);
        var extension = mimeType switch
        {
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => ".jpg"
        };

        var path = Path.Combine(_storageFolder, $"{_now():yyyyMMdd-HHmmss}-{Guid.NewGuid():N}{extension}");
        await File.WriteAllBytesAsync(path, image, cancellationToken);
        return path;
    }
}
