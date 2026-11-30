using CoHome.Entities.Common;

namespace CoHome.Entities;

public class Room : BaseEntity, IHouseScoped
{
    public int HouseId { get; set; }
    public House? House { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Odada kalabilecek en fazla kişi sayısı (1 veya 2).</summary>
    public int Capacity { get; set; } = 1;

    public ICollection<User> Users { get; set; } = new List<User>();
}
