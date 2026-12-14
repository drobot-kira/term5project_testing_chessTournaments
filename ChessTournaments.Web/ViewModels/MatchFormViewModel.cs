using ChessTournaments.Web.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ChessTournaments.Web.ViewModels;

public class MatchFormViewModel
{
    public int TournamentId { get; set; }
    public string TournamentName { get; set; } = string.Empty;
    public int MaxRounds { get; set; }

    public int WhitePlayerId { get; set; }
    public int BlackPlayerId { get; set; }
    public int RoundNumber { get; set; } = 1;
    public MatchResult Result { get; set; } = MatchResult.WhiteWin;

    public List<SelectListItem> Players { get; set; } = new();
}