using ChessTournaments.Web.Models;

namespace ChessTournaments.Web.Repositories;

public interface ITournamentRepository
{
    Task<List<Tournament>> GetAllAsync(string? search = null);
    Task<Tournament?> GetByIdAsync(int id);
    Task<Tournament> AddAsync(Tournament tournament);
    Task UpdateAsync(Tournament tournament);
    Task DeleteAsync(Tournament tournament);
    Task<bool> ExistsAtVenueOnDateAsync(int venueId, DateOnly date, int? excludeTournamentId = null);
    Task DeleteAllAsync();
}