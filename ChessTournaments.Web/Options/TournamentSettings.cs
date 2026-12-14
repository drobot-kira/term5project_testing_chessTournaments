namespace ChessTournaments.Web.Options;

public class TournamentSettings
{
    public const string SectionName = "TournamentSettings";

    public int DefaultMaxPlayers { get; set; } = 8;
    public int DefaultMaxRounds { get; set; } = 5;
    public bool AllowBulkDelete { get; set; } = false;
    public int MaxItemsPerRequest { get; set; } = 50;
}