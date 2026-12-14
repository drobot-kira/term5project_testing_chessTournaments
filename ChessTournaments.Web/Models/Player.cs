namespace ChessTournaments.Web.Models;

public class Player
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string SchoolClass { get; set; } = string.Empty;
    public string? ChessTitle { get; set; }

    public int TournamentId { get; set; }
    public Tournament? Tournament { get; set; }

    public ICollection<ChessMatch> WhiteMatches { get; set; } = new List<ChessMatch>();
    public ICollection<ChessMatch> BlackMatches { get; set; } = new List<ChessMatch>();
}