namespace CoHome.Entities.Common;

/// <summary>
/// Doğrudan bir eve ait olan varlıklar bu arayüzü uygular.
/// Böylece sorgular "yalnızca kendi evinin verisi" diye kolayca filtrelenebilir.
/// </summary>
public interface IHouseScoped
{
    int HouseId { get; set; }
}
