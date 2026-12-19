using ChessTournaments.Web.Models;
using ChessTournaments.Web.Options;
using ChessTournaments.Web.Repositories;
using Microsoft.Extensions.Options;

namespace ChessTournaments.Web.Services;

public class VenueService : IVenueService
{
    public const int MinAllowedBoards = 1;
    public const int MaxAllowedBoards = 32;

    private readonly IVenueRepository _venueRepository;
    private readonly TournamentSettings _settings;

    public VenueService(
        IVenueRepository venueRepository,
        IOptions<TournamentSettings> options)
    {
        _venueRepository = venueRepository;
        _settings = options.Value;
    }

    public async Task<List<Venue>> GetAllAsync(string? search = null)
    {
        var venues = await _venueRepository.GetAllAsync(search);
        return venues.Take(_settings.MaxItemsPerRequest).ToList();
    }

    public Task<Venue?> GetByIdAsync(int id) => _venueRepository.GetByIdAsync(id);

    public async Task<ServiceResult<Venue>> CreateAsync(Venue venue)
    {
        var validationError = ValidateVenue(venue);
        if (validationError != null)
            return ServiceResult<Venue>.Fail(validationError);

        var name = venue.Name.Trim();
        if (await _venueRepository.ExistsByNameAsync(name))
            return ServiceResult<Venue>.Fail($"Локація '{name}' вже існує.");

        venue.Name = name;
        venue.RoomNumber = venue.RoomNumber.Trim();

        var created = await _venueRepository.AddAsync(venue);
        return ServiceResult<Venue>.Ok(created);
    }

    public async Task<ServiceResult> UpdateAsync(Venue venue)
    {
        var existing = await _venueRepository.GetByIdAsync(venue.Id);
        if (existing == null)
            return ServiceResult.Fail("Локацію не знайдено.");

        var validationError = ValidateVenue(venue);
        if (validationError != null)
            return ServiceResult.Fail(validationError);

        var name = venue.Name.Trim();
        if (await _venueRepository.ExistsByNameAsync(name, excludeVenueId: existing.Id))
            return ServiceResult.Fail($"Локація '{name}' вже існує.");

        var maxRequiredPlayers = await _venueRepository.GetMaxPlayersAcrossTournamentsAsync(existing.Id);
        var newCapacity = venue.BoardsCount * 2;
        if (newCapacity < maxRequiredPlayers)
        {
            return ServiceResult.Fail(
                $"Неможливо встановити {venue.BoardsCount} дощок (місткість {newCapacity} учасників), оскільки в локації заплановано турнір на {maxRequiredPlayers} учасників.");
        }

        existing.Name = name;
        existing.RoomNumber = venue.RoomNumber.Trim();
        existing.BoardsCount = venue.BoardsCount;

        await _venueRepository.UpdateAsync(existing);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var existing = await _venueRepository.GetByIdAsync(id);
        if (existing == null)
            return ServiceResult.Fail("Локацію не знайдено.");

        if (await _venueRepository.HasTournamentsAsync(id))
            return ServiceResult.Fail("Неможливо видалити локацію, до якої прив'язані турніри.");

        await _venueRepository.DeleteAsync(existing);
        return ServiceResult.Ok();
    }

    public async Task DeleteAllAsync()
    {
        if (!_settings.AllowBulkDelete)
            throw new InvalidOperationException("Масове видалення локацій вимкнено в конфігурації.");

        await _venueRepository.DeleteAllAsync();
    }

    private static string? ValidateVenue(Venue venue)
    {
        if (string.IsNullOrWhiteSpace(venue.Name) || venue.Name.Trim().Length < 2)
            return "Назва локації повинна містити щонайменше 2 символи.";

        if (venue.Name.Trim().Length > 100)
            return "Назва локації не може перевищувати 100 символів.";

        if (string.IsNullOrWhiteSpace(venue.RoomNumber))
            return "Номер кабінету або залу є обов'язковим.";

        if (venue.RoomNumber.Trim().Length > 20)
            return "Номер кабінету не може перевищувати 20 символів.";

        if (venue.BoardsCount < MinAllowedBoards || venue.BoardsCount > MaxAllowedBoards)
            return $"Кількість шахових дощок має бути від {MinAllowedBoards} до {MaxAllowedBoards}.";

        return null;
    }
}