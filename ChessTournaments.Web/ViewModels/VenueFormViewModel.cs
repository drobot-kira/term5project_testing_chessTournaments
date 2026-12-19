namespace ChessTournaments.Web.ViewModels;

public class VenueFormViewModel
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? RoomNumber { get; set; }
    public int BoardsCount { get; set; } = 8;
}