namespace ChessTournaments.Web.Models;

public class ChessMatch
{
    public int Id { get; set; }

    public int TournamentId { get; set; }
    public Tournament? Tournament { get; set; }

    public int WhitePlayerId { get; set; }
    public Player? WhitePlayer { get; set; }

    public int BlackPlayerId { get; set; }
    public Player? BlackPlayer { get; set; }

    public int RoundNumber { get; set; }
    public MatchResult Result { get; set; }
    public DateTime PlayedAt { get; set; } = DateTime.UtcNow;
}