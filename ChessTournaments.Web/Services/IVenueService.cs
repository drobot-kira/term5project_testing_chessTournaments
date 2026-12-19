using ChessTournaments.Web.Models;

namespace ChessTournaments.Web.Services;

public interface IVenueService
{
    Task<List<Venue>> GetAllAsync(string? search = null);
    Task<Venue?> GetByIdAsync(int id);
    Task<ServiceResult<Venue>> CreateAsync(Venue venue);
    Task<ServiceResult> UpdateAsync(Venue venue);
    Task<ServiceResult> DeleteAsync(int id);
    Task DeleteAllAsync();
}