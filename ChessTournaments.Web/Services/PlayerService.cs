using System.Text.RegularExpressions;
using ChessTournaments.Web.Models;
using ChessTournaments.Web.Options;
using ChessTournaments.Web.Repositories;
using Microsoft.Extensions.Options;

namespace ChessTournaments.Web.Services;

public class PlayerService : IPlayerService
{
    public const int MinSchoolGrade = 1;
    public const int MaxSchoolGrade = 11;

    private static readonly Regex SchoolClassRegex =
        new(@"^\s*(\d{1,2})\s*-?\s*([А-Яа-яІіЇїЄєҐґA-Za-z])\s*$", RegexOptions.Compiled);

    private readonly IPlayerRepository _playerRepository;
    private readonly ITournamentRepository _tournamentRepository;
    private readonly IMatchRepository _matchRepository;
    private readonly TournamentSettings _settings;

    public PlayerService(
        IPlayerRepository playerRepository,
        ITournamentRepository tournamentRepository,
        IMatchRepository matchRepository,
        IOptions<TournamentSettings> options)
    {
        _playerRepository = playerRepository;
        _tournamentRepository = tournamentRepository;
        _matchRepository = matchRepository;
        _settings = options.Value;
    }

    public async Task<List<Player>> GetAllAsync(string? search = null)
    {
        var players = await _playerRepository.GetAllAsync(search);
        return players.Take(_settings.MaxItemsPerRequest).ToList();
    }

    public Task<Player?> GetByIdAsync(int id) => _playerRepository.GetByIdAsync(id);

    public async Task<ServiceResult<Player>> CreateAsync(Player player)
    {
        var (isValid, normalizedClass, error) = ValidatePlayerFields(player);
        if (!isValid)
            return ServiceResult<Player>.Fail(error!);

        var tournament = await _tournamentRepository.GetByIdAsync(player.TournamentId);
        if (tournament == null)
            return ServiceResult<Player>.Fail("Неможливо додати учасника: обраний турнір не існує.");

        var currentCount = await _playerRepository.CountByTournamentIdAsync(player.TournamentId);
        if (currentCount >= tournament.MaxPlayers)
            return ServiceResult<Player>.Fail(
                $"Досягнуто максимальної кількості учасників ({tournament.MaxPlayers}) у турнірі '{tournament.Name}'.");

        var fullName = player.FullName.Trim();
        if (await _playerRepository.ExistsByNameInTournamentAsync(player.TournamentId, fullName))
            return ServiceResult<Player>.Fail($"Учасник '{fullName}' вже зареєстрований у цьому турнірі.");

        player.FullName = fullName;
        player.SchoolClass = normalizedClass!;
        player.ChessTitle = string.IsNullOrWhiteSpace(player.ChessTitle) ? null : player.ChessTitle.Trim();

        var created = await _playerRepository.AddAsync(player);
        return ServiceResult<Player>.Ok(created);
    }

    public async Task<ServiceResult> UpdateAsync(Player player)
    {
        var existing = await _playerRepository.GetByIdAsync(player.Id);
        if (existing == null)
            return ServiceResult.Fail("Учасника не знайдено.");

        var (isValid, normalizedClass, error) = ValidatePlayerFields(player);
        if (!isValid)
            return ServiceResult.Fail(error!);

        var targetTournament = await _tournamentRepository.GetByIdAsync(player.TournamentId);
        if (targetTournament == null)
            return ServiceResult.Fail("Неможливо оновити учасника: обраний турнір не існує.");

        if (existing.TournamentId != player.TournamentId)
        {
            if (await _matchRepository.HasPlayerMatchesAsync(existing.Id))
                return ServiceResult.Fail("Неможливо перевести учасника в інший турнір, оскільки він вже зіграв партії.");

            var targetCount = await _playerRepository.CountByTournamentIdAsync(player.TournamentId);
            if (targetCount >= targetTournament.MaxPlayers)
                return ServiceResult.Fail(
                    $"Досягнуто максимальної кількості учасників ({targetTournament.MaxPlayers}) у цільовому турнірі.");
        }

        var fullName = player.FullName.Trim();
        if (await _playerRepository.ExistsByNameInTournamentAsync(player.TournamentId, fullName, excludePlayerId: existing.Id))
            return ServiceResult.Fail($"Учасник '{fullName}' вже зареєстрований у цьому турнірі.");

        existing.FullName = fullName;
        existing.SchoolClass = normalizedClass!;
        existing.ChessTitle = string.IsNullOrWhiteSpace(player.ChessTitle) ? null : player.ChessTitle.Trim();
        existing.TournamentId = player.TournamentId;

        await _playerRepository.UpdateAsync(existing);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var existing = await _playerRepository.GetByIdAsync(id);
        if (existing == null)
            return ServiceResult.Fail("Учасника не знайдено.");

        if (await _matchRepository.HasPlayerMatchesAsync(id))
            return ServiceResult.Fail("Неможливо видалити учасника, який вже має зіграні партії. Спочатку видаліть його партії.");

        await _playerRepository.DeleteAsync(existing);
        return ServiceResult.Ok();
    }

    public async Task DeleteAllAsync()
    {
        if (!_settings.AllowBulkDelete)
            throw new InvalidOperationException("Масове видалення учасників вимкнено в конфігурації.");

        await _playerRepository.DeleteAllAsync();
    }

    public static (bool IsValid, string? NormalizedClass, string? Error) TryNormalizeSchoolClass(string? schoolClass)
    {
        if (string.IsNullOrWhiteSpace(schoolClass))
            return (false, null, "Шкільний клас є обов'язковим (наприклад, '5-А' або '11Б').");

        var match = SchoolClassRegex.Match(schoolClass);
        if (!match.Success)
            return (false, null, "Шкільний клас має бути у форматі '5-А' або '10Б' (цифра класу та літера).");

        var grade = int.Parse(match.Groups[1].Value);
        if (grade < MinSchoolGrade || grade > MaxSchoolGrade)
            return (false, null, $"Номер шкільного класу має бути в межах від {MinSchoolGrade} до {MaxSchoolGrade}.");

        var letter = match.Groups[2].Value.ToUpperInvariant();
        return (true, $"{grade}-{letter}", null);
    }

    private static (bool IsValid, string? NormalizedClass, string? Error) ValidatePlayerFields(Player player)
    {
        if (string.IsNullOrWhiteSpace(player.FullName) || player.FullName.Trim().Length < 2)
            return (false, null, "ПІБ гравця повинне містити щонайменше 2 символи.");

        if (player.FullName.Trim().Length > 100)
            return (false, null, "ПІБ гравця не може перевищувати 100 символів.");

        if (!string.IsNullOrWhiteSpace(player.ChessTitle) && player.ChessTitle.Trim().Length > 50)
            return (false, null, "Назва розряду не може перевищувати 50 символів.");

        return TryNormalizeSchoolClass(player.SchoolClass);
    }
}