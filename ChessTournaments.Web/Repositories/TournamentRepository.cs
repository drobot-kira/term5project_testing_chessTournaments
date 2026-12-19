using ChessTournaments.Web.Data;
using ChessTournaments.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace ChessTournaments.Web.Repositories;

public class TournamentRepository : ITournamentRepository
{
    private readonly ChessDbContext _context;

    public TournamentRepository(ChessDbContext context)
    {
        _context = context;
    }

    public async Task<List<Tournament>> GetAllAsync(string? search = null)
    {
        var tournaments = await _context.Tournaments
            .Include(t => t.Venue)
            .Include(t => t.Players)
            .Include(t => t.Matches)
            .OrderBy(t => t.Date)
            .ThenBy(t => t.Name)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            tournaments = tournaments
                .Where(t => t.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return tournaments;
    }

    public async Task<Tournament?> GetByIdAsync(int id)
    {
        return await _context.Tournaments
            .Include(t => t.Venue)
            .Include(t => t.Players)
            .Include(t => t.Matches)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<Tournament> AddAsync(Tournament tournament)
    {
        _context.Tournaments.Add(tournament);
        await _context.SaveChangesAsync();
        return tournament;
    }

    public async Task UpdateAsync(Tournament tournament)
    {
        _context.Tournaments.Update(tournament);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Tournament tournament)
    {
        var matches = await _context.Matches
            .Where(m => m.TournamentId == tournament.Id)
            .ToListAsync();
        _context.Matches.RemoveRange(matches);

        var players = await _context.Players
            .Where(p => p.TournamentId == tournament.Id)
            .ToListAsync();
        _context.Players.RemoveRange(players);

        _context.Tournaments.Remove(tournament);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ExistsAtVenueOnDateAsync(int venueId, DateOnly date, int? excludeTournamentId = null)
    {
        return await _context.Tournaments.AnyAsync(t =>
            t.VenueId == venueId &&
            t.Date == date &&
            (!excludeTournamentId.HasValue || t.Id != excludeTournamentId.Value));
    }

    public async Task DeleteAllAsync()
    {
        _context.Matches.RemoveRange(await _context.Matches.ToListAsync());
        _context.Players.RemoveRange(await _context.Players.ToListAsync());
        _context.Tournaments.RemoveRange(await _context.Tournaments.ToListAsync());
        await _context.SaveChangesAsync();
    }
}