namespace ChessTournaments.Web.Services;

public class PlayerStanding
{
    public int Rank { get; set; }
    public int PlayerId { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public string SchoolClass { get; set; } = string.Empty;
    public string? ChessTitle { get; set; }
    public int Played { get; set; }
    public int Wins { get; set; }
    public int Draws { get; set; }
    public int Losses { get; set; }
    public double Points { get; set; }
}