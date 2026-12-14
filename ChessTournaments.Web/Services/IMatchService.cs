using ChessTournaments.Web.Models;

namespace ChessTournaments.Web.Services;

public interface IMatchService
{
    Task<List<ChessMatch>> GetByTournamentIdAsync(int tournamentId);
    Task<ServiceResult<ChessMatch>> RecordMatchAsync(ChessMatch match);
    Task<ServiceResult> DeleteAsync(int id);
    Task<List<PlayerStanding>> GetStandingsAsync(int tournamentId);
}