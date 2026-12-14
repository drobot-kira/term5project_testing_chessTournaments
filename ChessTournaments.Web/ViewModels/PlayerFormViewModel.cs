using Microsoft.AspNetCore.Mvc.Rendering;

namespace ChessTournaments.Web.ViewModels;

public class PlayerFormViewModel
{
    public int Id { get; set; }
    public string? FullName { get; set; }
    public string? SchoolClass { get; set; }
    public string? ChessTitle { get; set; }
    public int TournamentId { get; set; }

    public List<SelectListItem> Tournaments { get; set; } = new();
}