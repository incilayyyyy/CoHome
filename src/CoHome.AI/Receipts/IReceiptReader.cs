namespace CoHome.AI.Receipts;

/// <summary>Fiş fotoğrafını okuyup kalemlere ayıran servis.</summary>
public interface IReceiptReader
{
    /// <param name="image">Fiş görseli (arayüz en uzun kenarı 1600 px olacak şekilde küçültüp JPEG olarak verir).</param>
    /// <param name="categoryNames">Evin gider kategorileri; model kalemleri bunlardan birine yerleştirir.</param>
    /// <param name="inventoryNames">Stoktaki ürün adları; eşleşen kalemler stoka eklenir.</param>
    Task<ReceiptReadResult> ReadAsync(byte[] image, string mimeType, IReadOnlyList<string> categoryNames,
        IReadOnlyList<string> inventoryNames, CancellationToken cancellationToken = default);
}
