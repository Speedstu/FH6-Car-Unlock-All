namespace FH6CarUnlockAll.Core;

internal sealed class GrantService
{
    private static readonly (string Name, string Sql)[] Queries =
    [
        (
            "Sauvegarde de Profile0_FreeCars",
            "CREATE TABLE IF NOT EXISTS _backup_FH6CarUnlockAll_FreeCars AS " +
            "SELECT * FROM Profile0_FreeCars;"
        ),
        (
            "Sauvegarde de ContentOffersMapping",
            "CREATE TABLE IF NOT EXISTS _backup_FH6CarUnlockAll_ContentOffersMapping AS " +
            "SELECT * FROM ContentOffersMapping;"
        ),
        (
            "Création des offres manquantes",
            "INSERT OR IGNORE INTO ContentOffersMapping " +
            "(OfferId, ContentId, ContentType, IsPromo, IsAutoRedeem, ReleaseDateUTC, Quantity) " +
            "SELECT 99, CAST(c.Id AS TEXT), 1, 0, 1, '1969-04-20 00:00', 1 " +
            "FROM Data_Car c " +
            "WHERE c.Id <> 3300 " +
            "AND NOT EXISTS (" +
                "SELECT 1 FROM Profile0_Career_Garage g WHERE g.CarId = c.Id" +
            ") " +
            "AND NOT EXISTS (" +
                "SELECT 1 FROM Profile0_FreeCars f WHERE f.CarId = c.Id" +
            ") " +
            "AND NOT EXISTS (" +
                "SELECT 1 FROM ContentOffersMapping m " +
                "WHERE m.ContentType = 1 AND CAST(m.ContentId AS INTEGER) = c.Id" +
            ");"
        ),
        (
            "Mise en file des voitures manquantes",
            "INSERT OR IGNORE INTO Profile0_FreeCars (CarId, FreeCount) " +
            "SELECT c.Id, 1 " +
            "FROM Data_Car c " +
            "WHERE c.Id <> 3300 " +
            "AND NOT EXISTS (" +
                "SELECT 1 FROM Profile0_Career_Garage g WHERE g.CarId = c.Id" +
            ") " +
            "AND NOT EXISTS (" +
                "SELECT 1 FROM Profile0_FreeCars f WHERE f.CarId = c.Id" +
            ");"
        ),
        (
            "Normalisation de la file",
            "UPDATE Profile0_FreeCars " +
            "SET FreeCount = 1 " +
            "WHERE FreeCount IS NULL OR FreeCount < 1;"
        ),
    ];

    private readonly SqlExecutor _sql;

    public GrantService(SqlExecutor sql)
    {
        _sql = sql;
    }

    public void GrantMissingCars(Action<string> log)
    {
        ArgumentNullException.ThrowIfNull(log);

        foreach (var query in Queries)
        {
            log(query.Name + "…");
            _sql.Execute(query.Sql);
            log(query.Name + " : OK");
        }
    }
}
