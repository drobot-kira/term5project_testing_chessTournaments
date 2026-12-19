using ChessTournaments.Web.Models;
using ChessTournaments.Web.Options;
using ChessTournaments.Web.Services;
using ChessTournaments.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;

namespace ChessTournaments.Web.Controllers;

public class TournamentsController : Controller
{
    private readonly ITournamentService _tournamentService;
    private readonly IMatchService _matchService;
    private readonly IVenueService _venueService;
    private readonly TournamentSettings _settings;

    public TournamentsController(
        ITournamentService tournamentService,
        IMatchService matchService,
        IVenueService venueService,
        IOptions<TournamentSettings> options)
    {
        _tournamentService = tournamentService;
        _matchService = matchService;
        _venueService = venueService;
        _settings = options.Value;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search = null)
    {
        var tournaments = await _tournamentService.GetAllAsync(search);
        ViewBag.Search = search;
        return View(tournaments);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, string? schoolClass = null)
    {
        var tournament = await _tournamentService.GetByIdAsync(id);
        if (tournament == null)
        {
            TempData["Error"] = $"Турнір з ID {id} не знайдено.";
            return RedirectToAction(nameof(Index));
        }

        var filteredPlayers = await _tournamentService.GetPlayersFilteredByClassAsync(id, schoolClass);
        var matches = await _matchService.GetByTournamentIdAsync(id);
        var standings = await _matchService.GetStandingsAsync(id);

        var vm = new TournamentDetailsViewModel
        {
            Tournament = tournament,
            Players = filteredPlayers,
            Matches = matches,
            Standings = standings,
            SchoolClassFilter = schoolClass,
            TotalPlayersCount = tournament.Players.Count
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new TournamentFormViewModel
        {
            Date = DateOnly.FromDateTime(DateTime.Today),
            MaxPlayers = _settings.DefaultMaxPlayers,
            MaxRounds = _settings.DefaultMaxRounds,
            Venues = await BuildVenuesSelectListAsync(null)
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TournamentFormViewModel vm)
    {
        var tournament = new Tournament
        {
            Name = vm.Name ?? string.Empty,
            Date = vm.Date,
            ChiefArbiter = vm.ChiefArbiter,
            MaxPlayers = vm.MaxPlayers,
            MaxRounds = vm.MaxRounds,
            VenueId = vm.VenueId
        };

        var result = await _tournamentService.CreateAsync(tournament);
        if (!result.IsSuccess)
        {
            ViewBag.Error = result.ErrorMessage;
            vm.Venues = await BuildVenuesSelectListAsync(vm.VenueId);
            return View(vm);
        }

        TempData["Success"] = $"Турнір '{result.Data!.Name}' успішно створено.";
        return RedirectToAction(nameof(Details), new { id = result.Data.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var tournament = await _tournamentService.GetByIdAsync(id);
        if (tournament == null)
        {
            TempData["Error"] = $"Турнір з ID {id} не знайдено.";
            return RedirectToAction(nameof(Index));
        }

        var vm = new TournamentFormViewModel
        {
            Id = tournament.Id,
            Name = tournament.Name,
            Date = tournament.Date,
            ChiefArbiter = tournament.ChiefArbiter,
            MaxPlayers = tournament.MaxPlayers,
            MaxRounds = tournament.MaxRounds,
            VenueId = tournament.VenueId,
            Venues = await BuildVenuesSelectListAsync(tournament.VenueId)
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TournamentFormViewModel vm)
    {
        vm.Id = id;
        var tournament = new Tournament
        {
            Id = id,
            Name = vm.Name ?? string.Empty,
            Date = vm.Date,
            ChiefArbiter = vm.ChiefArbiter,
            MaxPlayers = vm.MaxPlayers,
            MaxRounds = vm.MaxRounds,
            VenueId = vm.VenueId
        };

        var result = await _tournamentService.UpdateAsync(tournament);
        if (!result.IsSuccess)
        {
            ViewBag.Error = result.ErrorMessage;
            vm.Venues = await BuildVenuesSelectListAsync(vm.VenueId);
            return View(vm);
        }

        TempData["Success"] = "Дані турніру успішно оновлено.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _tournamentService.DeleteAsync(id);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Турнір та всі пов'язані дані видалено.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAll()
    {
        try
        {
            await _tournamentService.DeleteAllAsync();
            TempData["Success"] = "Усі турніри успішно видалено.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<List<SelectListItem>> BuildVenuesSelectListAsync(int? selectedId)
    {
        var venues = await _venueService.GetAllAsync();
        return venues.Select(v => new SelectListItem
        {
            Value = v.Id.ToString(),
            Text = $"{v.Name} (каб. {v.RoomNumber}, до {v.BoardsCount * 2} уч.)",
            Selected = selectedId.HasValue && v.Id == selectedId.Value
        }).ToList();
    }
}