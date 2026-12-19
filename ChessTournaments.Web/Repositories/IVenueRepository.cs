using ChessTournaments.Web.Models;

namespace ChessTournaments.Web.Repositories;

public interface IVenueRepository
{
    Task<List<Venue>> GetAllAsync(string? search = null);
    Task<Venue?> GetByIdAsync(int id);
    Task<Venue> AddAsync(Venue venue);
    Task UpdateAsync(Venue venue);
    Task DeleteAsync(Venue venue);
    Task<bool> ExistsByNameAsync(string name, int? excludeVenueId = null);
    Task<bool> HasTournamentsAsync(int venueId);
    Task<int> GetMaxPlayersAcrossTournamentsAsync(int venueId);
    Task DeleteAllAsync();
}