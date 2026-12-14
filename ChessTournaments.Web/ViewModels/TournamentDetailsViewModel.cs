using ChessTournaments.Web.Models;
using ChessTournaments.Web.Services;

namespace ChessTournaments.Web.ViewModels;

public class TournamentDetailsViewModel
{
    public Tournament Tournament { get; set; } = default!;
    public List<Player> Players { get; set; } = new();
    public List<ChessMatch> Matches { get; set; } = new();
    public List<PlayerStanding> Standings { get; set; } = new();
    public string? SchoolClassFilter { get; set; }
    public int TotalPlayersCount { get; set; }
}