namespace CoHome.Business.Balances;

/// <summary>Borç sadeleştirme sonucunda önerilen tek bir ödeme: kim, kime, ne kadar.</summary>
public record Transfer(int FromUserId, int ToUserId, decimal Amount);
