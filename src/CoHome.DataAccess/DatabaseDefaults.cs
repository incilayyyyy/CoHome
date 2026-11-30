namespace CoHome.DataAccess;

public static class DatabaseDefaults
{
    /// <summary>
    /// Visual Studio ile gelen SQL Server LocalDB'ye Windows oturumuyla bağlanır.
    /// Şifre içermediği için repoda tutulması güvenlidir.
    /// </summary>
    public const string LocalDbConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=CoHomeDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";
}
