namespace ChessTournaments.Web.ViewModels;

public class TournamentFormViewModel
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public string? ChiefArbiter { get; set; }
    public int MaxPlayers { get; set; } = 8;
    public int MaxRounds { get; set; } = 5;
}