using CoHome.Entities.Common;

namespace CoHome.Entities;

public class ExpenseCategory : BaseEntity, IHouseScoped
{
    public int HouseId { get; set; }
    public House? House { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Bu kategorideki giderler varsayılan olarak ortak mı (ör. fatura evet, kişisel atıştırmalık hayır)?</summary>
    public bool DefaultShared { get; set; } = true;

    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
}
