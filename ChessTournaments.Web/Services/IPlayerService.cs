using ChessTournaments.Web.Models;

namespace ChessTournaments.Web.Services;

public interface IPlayerService
{
    Task<List<Player>> GetAllAsync(string? search = null);
    Task<Player?> GetByIdAsync(int id);
    Task<ServiceResult<Player>> CreateAsync(Player player);
    Task<ServiceResult> UpdateAsync(Player player);
    Task<ServiceResult> DeleteAsync(int id);
    Task DeleteAllAsync();
}