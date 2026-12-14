using ChessTournaments.Web.Models;

namespace ChessTournaments.Web.Services;

public interface ITournamentService
{
    Task<List<Tournament>> GetAllAsync(string? search = null);
    Task<Tournament?> GetByIdAsync(int id);
    Task<ServiceResult<Tournament>> CreateAsync(Tournament tournament);
    Task<ServiceResult> UpdateAsync(Tournament tournament);
    Task<ServiceResult> DeleteAsync(int id);
    Task DeleteAllAsync();
    Task<List<Player>> GetPlayersFilteredByClassAsync(int tournamentId, string? schoolClass = null);
}