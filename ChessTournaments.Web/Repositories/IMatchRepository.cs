using ChessTournaments.Web.Models;

namespace ChessTournaments.Web.Repositories;

public interface IMatchRepository
{
    Task<List<ChessMatch>> GetAllAsync();
    Task<List<ChessMatch>> GetByTournamentIdAsync(int tournamentId);
    Task<ChessMatch?> GetByIdAsync(int id);
    Task<ChessMatch> AddAsync(ChessMatch match);
    Task DeleteAsync(ChessMatch match);
    Task<bool> HasPlayerMatchesAsync(int playerId);
    Task<bool> HasPlayerPlayedInRoundAsync(int tournamentId, int roundNumber, int playerId);
    Task<bool> HavePlayersPlayedEachOtherAsync(int tournamentId, int player1Id, int player2Id);
}