namespace OtticaNET11.Shared.Security;

public static class Ruoli
{
    public const string Titolare = "Titolare";
    public const string Ottico = "Ottico";
    public const string Commesso = "Commesso";
}

public static class PolicyNames
{
    public const string SoloTitolare = "SoloTitolare";
    public const string AreaClinica = "AreaClinica"; // Titolare + Ottico
    public const string VenditaBase = "VenditaBase"; // Tutti gli operatori attivi
}

