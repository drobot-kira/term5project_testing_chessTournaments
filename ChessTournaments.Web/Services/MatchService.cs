using ChessTournaments.Web.Models;
using ChessTournaments.Web.Repositories;

namespace ChessTournaments.Web.Services;

public class MatchService : IMatchService
{
    private readonly IMatchRepository _matchRepository;
    private readonly ITournamentRepository _tournamentRepository;
    private readonly IPlayerRepository _playerRepository;

    public MatchService(
        IMatchRepository matchRepository,
        ITournamentRepository tournamentRepository,
        IPlayerRepository playerRepository)
    {
        _matchRepository = matchRepository;
        _tournamentRepository = tournamentRepository;
        _playerRepository = playerRepository;
    }

    public Task<List<ChessMatch>> GetByTournamentIdAsync(int tournamentId) =>
        _matchRepository.GetByTournamentIdAsync(tournamentId);

    public async Task<ServiceResult<ChessMatch>> RecordMatchAsync(ChessMatch match)
    {
        var tournament = await _tournamentRepository.GetByIdAsync(match.TournamentId);
        if (tournament == null)
            return ServiceResult<ChessMatch>.Fail("Турнір не знайдено.");

        if (match.RoundNumber < 1 || match.RoundNumber > tournament.MaxRounds)
            return ServiceResult<ChessMatch>.Fail(
                $"Номер туру має бути в межах від 1 до {tournament.MaxRounds}.");

        if (match.WhitePlayerId == match.BlackPlayerId)
            return ServiceResult<ChessMatch>.Fail("Гравець не може зіграти партію сам із собою.");

        var whitePlayer = await _playerRepository.GetByIdAsync(match.WhitePlayerId);
        var blackPlayer = await _playerRepository.GetByIdAsync(match.BlackPlayerId);

        if (whitePlayer == null || blackPlayer == null)
            return ServiceResult<ChessMatch>.Fail("Одного або обох гравців не знайдено.");

        if (whitePlayer.TournamentId != match.TournamentId || blackPlayer.TournamentId != match.TournamentId)
            return ServiceResult<ChessMatch>.Fail("Обидва гравці повинні належати до обраного турніру.");

        if (!Enum.IsDefined(typeof(MatchResult), match.Result))
            return ServiceResult<ChessMatch>.Fail("Вказано некоректний результат партії.");

        if (await _matchRepository.HasPlayerPlayedInRoundAsync(match.TournamentId, match.RoundNumber, match.WhitePlayerId))
            return ServiceResult<ChessMatch>.Fail($"Гравець '{whitePlayer.FullName}' вже зіграв партію у турі №{match.RoundNumber}.");

        if (await _matchRepository.HasPlayerPlayedInRoundAsync(match.TournamentId, match.RoundNumber, match.BlackPlayerId))
            return ServiceResult<ChessMatch>.Fail($"Гравець '{blackPlayer.FullName}' вже зіграв партію у турі №{match.RoundNumber}.");

        if (await _matchRepository.HavePlayersPlayedEachOtherAsync(match.TournamentId, match.WhitePlayerId, match.BlackPlayerId))
            return ServiceResult<ChessMatch>.Fail("Ця пара гравців вже зіграла між собою у цьому турнірі.");

        match.PlayedAt = DateTime.UtcNow;
        var created = await _matchRepository.AddAsync(match);
        return ServiceResult<ChessMatch>.Ok(created);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var existing = await _matchRepository.GetByIdAsync(id);
        if (existing == null)
            return ServiceResult.Fail("Партію не знайдено.");

        await _matchRepository.DeleteAsync(existing);
        return ServiceResult.Ok();
    }

    public async Task<List<PlayerStanding>> GetStandingsAsync(int tournamentId)
    {
        var players = await _playerRepository.GetByTournamentIdAsync(tournamentId);
        var matches = await _matchRepository.GetByTournamentIdAsync(tournamentId);

        var table = players.ToDictionary(
            p => p.Id,
            p => new PlayerStanding
            {
                PlayerId = p.Id,
                PlayerName = p.FullName,
                SchoolClass = p.SchoolClass,
                ChessTitle = p.ChessTitle
            });

        foreach (var match in matches)
        {
            if (!table.TryGetValue(match.WhitePlayerId, out var white) ||
                !table.TryGetValue(match.BlackPlayerId, out var black))
                continue;

            white.Played++;
            black.Played++;

            switch (match.Result)
            {
                case MatchResult.WhiteWin:
                    white.Wins++;
                    white.Points += 1.0;
                    black.Losses++;
                    break;
                case MatchResult.BlackWin:
                    black.Wins++;
                    black.Points += 1.0;
                    white.Losses++;
                    break;
                case MatchResult.Draw:
                    white.Draws++;
                    black.Draws++;
                    white.Points += 0.5;
                    black.Points += 0.5;
                    break;
            }
        }

        var sorted = table.Values
            .OrderByDescending(s => s.Points)
            .ThenByDescending(s => s.Wins)
            .ThenBy(s => s.PlayerName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        for (int i = 0; i < sorted.Count; i++)
        {
            sorted[i].Rank = i + 1;
        }

        return sorted;
    }
}