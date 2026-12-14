using ChessTournaments.Web.Data;
using ChessTournaments.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace ChessTournaments.Web.Repositories;

public class PlayerRepository : IPlayerRepository
{
    private readonly ChessDbContext _context;

    public PlayerRepository(ChessDbContext context)
    {
        _context = context;
    }

    public async Task<List<Player>> GetAllAsync(string? search = null)
    {
        var players = await _context.Players
            .Include(p => p.Tournament)
            .OrderBy(p => p.FullName)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            players = players
                .Where(p => p.FullName.Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return players;
    }

    public async Task<List<Player>> GetByTournamentIdAsync(int tournamentId)
    {
        return await _context.Players
            .Include(p => p.Tournament)
            .Where(p => p.TournamentId == tournamentId)
            .OrderBy(p => p.FullName)
            .ToListAsync();
    }

    public async Task<Player?> GetByIdAsync(int id)
    {
        return await _context.Players
            .Include(p => p.Tournament)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Player> AddAsync(Player player)
    {
        _context.Players.Add(player);
        await _context.SaveChangesAsync();
        return player;
    }

    public async Task UpdateAsync(Player player)
    {
        _context.Players.Update(player);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Player player)
    {
        _context.Players.Remove(player);
        await _context.SaveChangesAsync();
    }

    public async Task<int> CountByTournamentIdAsync(int tournamentId)
    {
        return await _context.Players.CountAsync(p => p.TournamentId == tournamentId);
    }

    public async Task<bool> ExistsByNameInTournamentAsync(int tournamentId, string fullName, int? excludePlayerId = null)
    {
        var normalized = fullName.Trim();
        var players = await _context.Players
            .Where(p => p.TournamentId == tournamentId)
            .ToListAsync();

        return players.Any(p =>
            p.Id != excludePlayerId &&
            p.FullName.Trim().Equals(normalized, StringComparison.OrdinalIgnoreCase));
    }

    public async Task DeleteAllAsync()
    {
        _context.Matches.RemoveRange(await _context.Matches.ToListAsync());
        _context.Players.RemoveRange(await _context.Players.ToListAsync());
        await _context.SaveChangesAsync();
    }
}