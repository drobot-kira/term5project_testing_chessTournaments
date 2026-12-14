using ChessTournaments.Web.Models;
using ChessTournaments.Web.Options;
using ChessTournaments.Web.Services;
using ChessTournaments.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ChessTournaments.Web.Controllers;

public class TournamentsController : Controller
{
    private readonly ITournamentService _tournamentService;
    private readonly IMatchService _matchService;
    private readonly TournamentSettings _settings;

    public TournamentsController(
        ITournamentService tournamentService,
        IMatchService matchService,
        IOptions<TournamentSettings> options)
    {
        _tournamentService = tournamentService;
        _matchService = matchService;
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
    public IActionResult Create()
    {
        var vm = new TournamentFormViewModel
        {
            Date = DateOnly.FromDateTime(DateTime.Today),
            MaxPlayers = _settings.DefaultMaxPlayers,
            MaxRounds = _settings.DefaultMaxRounds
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
            MaxRounds = vm.MaxRounds
        };

        var result = await _tournamentService.CreateAsync(tournament);
        if (!result.IsSuccess)
        {
            ViewBag.Error = result.ErrorMessage;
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
            MaxRounds = tournament.MaxRounds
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
            MaxRounds = vm.MaxRounds
        };

        var result = await _tournamentService.UpdateAsync(tournament);
        if (!result.IsSuccess)
        {
            ViewBag.Error = result.ErrorMessage;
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
}