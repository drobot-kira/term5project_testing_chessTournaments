using ChessTournaments.Web.Data;
using ChessTournaments.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace ChessTournaments.Web.Repositories;

public class VenueRepository : IVenueRepository
{
    private readonly ChessDbContext _context;

    public VenueRepository(ChessDbContext context)
    {
        _context = context;
    }

    public async Task<List<Venue>> GetAllAsync(string? search = null)
    {
        var venues = await _context.Venues
            .Include(v => v.Tournaments)
            .OrderBy(v => v.Name)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            venues = venues
                .Where(v =>
                    v.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    v.RoomNumber.Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return venues;
    }

    public async Task<Venue?> GetByIdAsync(int id)
    {
        return await _context.Venues
            .Include(v => v.Tournaments)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<Venue> AddAsync(Venue venue)
    {
        _context.Venues.Add(venue);
        await _context.SaveChangesAsync();
        return venue;
    }

    public async Task UpdateAsync(Venue venue)
    {
        _context.Venues.Update(venue);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Venue venue)
    {
        _context.Venues.Remove(venue);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ExistsByNameAsync(string name, int? excludeVenueId = null)
    {
        var normalized = name.Trim();
        var venues = await _context.Venues.ToListAsync();

        return venues.Any(v =>
            v.Id != excludeVenueId &&
            v.Name.Trim().Equals(normalized, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<bool> HasTournamentsAsync(int venueId)
    {
        return await _context.Tournaments.AnyAsync(t => t.VenueId == venueId);
    }

    public async Task<int> GetMaxPlayersAcrossTournamentsAsync(int venueId)
    {
        var limits = await _context.Tournaments
            .Where(t => t.VenueId == venueId)
            .Select(t => t.MaxPlayers)
            .ToListAsync();

        return limits.Count == 0 ? 0 : limits.Max();
    }

    public async Task DeleteAllAsync()
    {
        var linkedTournaments = await _context.Tournaments
            .Where(t => t.VenueId != null)
            .ToListAsync();

        foreach (var tournament in linkedTournaments)
        {
            tournament.VenueId = null;
        }

        _context.Venues.RemoveRange(await _context.Venues.ToListAsync());
        await _context.SaveChangesAsync();
    }
}