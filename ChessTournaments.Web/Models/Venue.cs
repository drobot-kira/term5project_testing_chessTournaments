namespace ChessTournaments.Web.Models;

public class Venue
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public int BoardsCount { get; set; } = 8;

    public ICollection<Tournament> Tournaments { get; set; } = new List<Tournament>();
}