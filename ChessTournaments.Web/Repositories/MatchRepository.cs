using ChessTournaments.Web.Data;
using ChessTournaments.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace ChessTournaments.Web.Repositories;

public class MatchRepository : IMatchRepository
{
    private readonly ChessDbContext _context;

    public MatchRepository(ChessDbContext context)
    {
        _context = context;
    }

    public async Task<List<ChessMatch>> GetAllAsync()
    {
        return await _context.Matches
            .Include(m => m.Tournament)
            .Include(m => m.WhitePlayer)
            .Include(m => m.BlackPlayer)
            .OrderByDescending(m => m.PlayedAt)
            .ToListAsync();
    }

    public async Task<List<ChessMatch>> GetByTournamentIdAsync(int tournamentId)
    {
        return await _context.Matches
            .Include(m => m.WhitePlayer)
            .Include(m => m.BlackPlayer)
            .Where(m => m.TournamentId == tournamentId)
            .OrderBy(m => m.RoundNumber)
            .ThenBy(m => m.Id)
            .ToListAsync();
    }

    public async Task<ChessMatch?> GetByIdAsync(int id)
    {
        return await _context.Matches
            .Include(m => m.Tournament)
            .Include(m => m.WhitePlayer)
            .Include(m => m.BlackPlayer)
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<ChessMatch> AddAsync(ChessMatch match)
    {
        _context.Matches.Add(match);
        await _context.SaveChangesAsync();
        return match;
    }

    public async Task DeleteAsync(ChessMatch match)
    {
        _context.Matches.Remove(match);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> HasPlayerMatchesAsync(int playerId)
    {
        return await _context.Matches
            .AnyAsync(m => m.WhitePlayerId == playerId || m.BlackPlayerId == playerId);
    }

    public async Task<bool> HasPlayerPlayedInRoundAsync(int tournamentId, int roundNumber, int playerId)
    {
        return await _context.Matches.AnyAsync(m =>
            m.TournamentId == tournamentId &&
            m.RoundNumber == roundNumber &&
            (m.WhitePlayerId == playerId || m.BlackPlayerId == playerId));
    }

    public async Task<bool> HavePlayersPlayedEachOtherAsync(int tournamentId, int player1Id, int player2Id)
    {
        return await _context.Matches.AnyAsync(m =>
            m.TournamentId == tournamentId &&
            ((m.WhitePlayerId == player1Id && m.BlackPlayerId == player2Id) ||
             (m.WhitePlayerId == player2Id && m.BlackPlayerId == player1Id)));
    }
}