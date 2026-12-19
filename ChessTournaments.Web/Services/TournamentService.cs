using ChessTournaments.Web.Models;
using ChessTournaments.Web.Options;
using ChessTournaments.Web.Repositories;
using Microsoft.Extensions.Options;

namespace ChessTournaments.Web.Services;

public class TournamentService : ITournamentService
{
    public const int MinAllowedPlayers = 2;
    public const int MaxAllowedPlayers = 64;
    public const int MinAllowedRounds = 1;
    public const int MaxAllowedRounds = 15;

    private readonly ITournamentRepository _tournamentRepository;
    private readonly IPlayerRepository _playerRepository;
    private readonly IVenueRepository _venueRepository;
    private readonly TournamentSettings _settings;

    public TournamentService(
        ITournamentRepository tournamentRepository,
        IPlayerRepository playerRepository,
        IVenueRepository venueRepository,
        IOptions<TournamentSettings> options)
    {
        _tournamentRepository = tournamentRepository;
        _playerRepository = playerRepository;
        _venueRepository = venueRepository;
        _settings = options.Value;
    }

    public async Task<List<Tournament>> GetAllAsync(string? search = null)
    {
        var tournaments = await _tournamentRepository.GetAllAsync(search);
        return tournaments.Take(_settings.MaxItemsPerRequest).ToList();
    }

    public Task<Tournament?> GetByIdAsync(int id) => _tournamentRepository.GetByIdAsync(id);

    public async Task<ServiceResult<Tournament>> CreateAsync(Tournament tournament)
    {
        var validationError = ValidateTournament(tournament);
        if (validationError != null)
            return ServiceResult<Tournament>.Fail(validationError);

        var venueError = await ValidateVenueAssignmentAsync(
            tournament.VenueId,
            tournament.Date,
            tournament.MaxPlayers);
        if (venueError != null)
            return ServiceResult<Tournament>.Fail(venueError);

        tournament.Name = tournament.Name.Trim();
        tournament.ChiefArbiter = string.IsNullOrWhiteSpace(tournament.ChiefArbiter)
            ? null
            : tournament.ChiefArbiter.Trim();

        var created = await _tournamentRepository.AddAsync(tournament);
        return ServiceResult<Tournament>.Ok(created);
    }

    public async Task<ServiceResult> UpdateAsync(Tournament tournament)
    {
        var existing = await _tournamentRepository.GetByIdAsync(tournament.Id);
        if (existing == null)
            return ServiceResult.Fail("Турнір не знайдено.");

        var validationError = ValidateTournament(tournament);
        if (validationError != null)
            return ServiceResult.Fail(validationError);

        var registeredPlayers = await _playerRepository.CountByTournamentIdAsync(tournament.Id);
        if (tournament.MaxPlayers < registeredPlayers)
        {
            return ServiceResult.Fail(
                $"Неможливо встановити ліміт {tournament.MaxPlayers}, оскільки вже зареєстровано {registeredPlayers} учасників.");
        }

        var venueError = await ValidateVenueAssignmentAsync(
            tournament.VenueId,
            tournament.Date,
            tournament.MaxPlayers,
            excludeTournamentId: existing.Id);
        if (venueError != null)
            return ServiceResult.Fail(venueError);

        existing.Name = tournament.Name.Trim();
        existing.Date = tournament.Date;
        existing.ChiefArbiter = string.IsNullOrWhiteSpace(tournament.ChiefArbiter)
            ? null
            : tournament.ChiefArbiter.Trim();
        existing.MaxPlayers = tournament.MaxPlayers;
        existing.MaxRounds = tournament.MaxRounds;
        existing.VenueId = tournament.VenueId;

        await _tournamentRepository.UpdateAsync(existing);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var existing = await _tournamentRepository.GetByIdAsync(id);
        if (existing == null)
            return ServiceResult.Fail("Турнір не знайдено.");

        await _tournamentRepository.DeleteAsync(existing);
        return ServiceResult.Ok();
    }

    public async Task DeleteAllAsync()
    {
        if (!_settings.AllowBulkDelete)
            throw new InvalidOperationException("Масове видалення турнірів вимкнено в конфігурації.");

        await _tournamentRepository.DeleteAllAsync();
    }

    public async Task<List<Player>> GetPlayersFilteredByClassAsync(int tournamentId, string? schoolClass = null)
    {
        var players = await _playerRepository.GetByTournamentIdAsync(tournamentId);
        if (string.IsNullOrWhiteSpace(schoolClass))
            return players;

        var normalizedFilter = schoolClass.Trim().Replace("-", string.Empty).Replace(" ", string.Empty);
        var isGradeOnly = normalizedFilter.All(char.IsDigit);

        return players
            .Where(p => MatchesSchoolClass(p.SchoolClass, normalizedFilter, isGradeOnly))
            .ToList();
    }

    private async Task<string?> ValidateVenueAssignmentAsync(
        int? venueId,
        DateOnly date,
        int maxPlayers,
        int? excludeTournamentId = null)
    {
        if (!venueId.HasValue)
            return null;

        var venue = await _venueRepository.GetByIdAsync(venueId.Value);
        if (venue == null)
            return "Обрану локацію не знайдено.";

        var maxCapacity = venue.BoardsCount * 2;
        if (maxPlayers > maxCapacity)
        {
            return $"Локація '{venue.Name}' вміщує максимум {maxCapacity} учасників ({venue.BoardsCount} дощок), а в турнірі задано {maxPlayers}.";
        }

        if (await _tournamentRepository.ExistsAtVenueOnDateAsync(venueId.Value, date, excludeTournamentId))
        {
            return $"Локація '{venue.Name}' вже зайнята іншим турніром на дату {date:yyyy-MM-dd}.";
        }

        return null;
    }

    private static string? ValidateTournament(Tournament tournament)
    {
        if (string.IsNullOrWhiteSpace(tournament.Name) || tournament.Name.Trim().Length < 2)
            return "Назва турніру повинна містити щонайменше 2 символи.";

        if (tournament.Name.Trim().Length > 100)
            return "Назва турніру не може перевищувати 100 символів.";

        if (!string.IsNullOrWhiteSpace(tournament.ChiefArbiter) && tournament.ChiefArbiter.Trim().Length > 50)
            return "ПІБ головного судді не може перевищувати 50 символів.";

        if (tournament.Date < DateOnly.FromDateTime(DateTime.Today))
            return "Дата турніру не може бути в минулому.";

        if (tournament.MaxPlayers < MinAllowedPlayers || tournament.MaxPlayers > MaxAllowedPlayers)
            return $"Максимальна кількість учасників має бути від {MinAllowedPlayers} до {MaxAllowedPlayers}.";

        if (tournament.MaxRounds < MinAllowedRounds || tournament.MaxRounds > MaxAllowedRounds)
            return $"Кількість турів має бути від {MinAllowedRounds} до {MaxAllowedRounds}.";

        return null;
    }

    private static bool MatchesSchoolClass(string playerClass, string normalizedFilter, bool isGradeOnly)
    {
        var normalizedClass = playerClass.Trim().Replace("-", string.Empty).Replace(" ", string.Empty);
        if (isGradeOnly)
        {
            var gradeDigits = new string(normalizedClass.TakeWhile(char.IsDigit).ToArray());
            return gradeDigits.Equals(normalizedFilter, StringComparison.OrdinalIgnoreCase);
        }

        return normalizedClass.Equals(normalizedFilter, StringComparison.OrdinalIgnoreCase);
    }
}