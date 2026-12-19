namespace ChessTournaments.Web.Models;

public class Tournament
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public string? ChiefArbiter { get; set; }
    public int MaxPlayers { get; set; } = 8;
    public int MaxRounds { get; set; } = 5;

    public int? VenueId { get; set; }
    public Venue? Venue { get; set; }

    public ICollection<Player> Players { get; set; } = new List<Player>();
    public ICollection<ChessMatch> Matches { get; set; } = new List<ChessMatch>();
}