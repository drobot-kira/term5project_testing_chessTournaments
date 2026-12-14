using ChessTournaments.Web.Models;

namespace ChessTournaments.Web.Repositories;

public interface IPlayerRepository
{
    Task<List<Player>> GetAllAsync(string? search = null);
    Task<List<Player>> GetByTournamentIdAsync(int tournamentId);
    Task<Player?> GetByIdAsync(int id);
    Task<Player> AddAsync(Player player);
    Task UpdateAsync(Player player);
    Task DeleteAsync(Player player);
    Task<int> CountByTournamentIdAsync(int tournamentId);
    Task<bool> ExistsByNameInTournamentAsync(int tournamentId, string fullName, int? excludePlayerId = null);
    Task DeleteAllAsync();
}