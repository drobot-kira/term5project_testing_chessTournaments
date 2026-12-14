using ChessTournaments.Web.Models;
using ChessTournaments.Web.Services;
using ChessTournaments.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ChessTournaments.Web.Controllers;

public class PlayersController : Controller
{
    private readonly IPlayerService _playerService;
    private readonly ITournamentService _tournamentService;

    public PlayersController(
        IPlayerService playerService,
        ITournamentService tournamentService)
    {
        _playerService = playerService;
        _tournamentService = tournamentService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search = null)
    {
        var players = await _playerService.GetAllAsync(search);
        ViewBag.Search = search;
        return View(players);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? tournamentId = null)
    {
        var vm = new PlayerFormViewModel
        {
            TournamentId = tournamentId ?? 0,
            Tournaments = await BuildTournamentsSelectListAsync(tournamentId)
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PlayerFormViewModel vm)
    {
        var player = new Player
        {
            FullName = vm.FullName ?? string.Empty,
            SchoolClass = vm.SchoolClass ?? string.Empty,
            ChessTitle = vm.ChessTitle,
            TournamentId = vm.TournamentId
        };

        var result = await _playerService.CreateAsync(player);
        if (!result.IsSuccess)
        {
            ViewBag.Error = result.ErrorMessage;
            vm.Tournaments = await BuildTournamentsSelectListAsync(vm.TournamentId);
            return View(vm);
        }

        TempData["Success"] = $"Учасника '{result.Data!.FullName}' успішно зареєстровано.";
        return RedirectToAction("Details", "Tournaments", new { id = result.Data.TournamentId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var player = await _playerService.GetByIdAsync(id);
        if (player == null)
        {
            TempData["Error"] = $"Учасника з ID {id} не знайдено.";
            return RedirectToAction(nameof(Index));
        }

        var vm = new PlayerFormViewModel
        {
            Id = player.Id,
            FullName = player.FullName,
            SchoolClass = player.SchoolClass,
            ChessTitle = player.ChessTitle,
            TournamentId = player.TournamentId,
            Tournaments = await BuildTournamentsSelectListAsync(player.TournamentId)
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PlayerFormViewModel vm)
    {
        vm.Id = id;
        var player = new Player
        {
            Id = id,
            FullName = vm.FullName ?? string.Empty,
            SchoolClass = vm.SchoolClass ?? string.Empty,
            ChessTitle = vm.ChessTitle,
            TournamentId = vm.TournamentId
        };

        var result = await _playerService.UpdateAsync(player);
        if (!result.IsSuccess)
        {
            ViewBag.Error = result.ErrorMessage;
            vm.Tournaments = await BuildTournamentsSelectListAsync(vm.TournamentId);
            return View(vm);
        }

        TempData["Success"] = "Дані учасника успішно оновлено.";
        return RedirectToAction("Details", "Tournaments", new { id = vm.TournamentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int? returnTournamentId = null)
    {
        var result = await _playerService.DeleteAsync(id);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Учасника видалено.";
        }

        if (returnTournamentId.HasValue)
            return RedirectToAction("Details", "Tournaments", new { id = returnTournamentId.Value });

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAll()
    {
        try
        {
            await _playerService.DeleteAllAsync();
            TempData["Success"] = "Усіх учасників успішно видалено.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<List<SelectListItem>> BuildTournamentsSelectListAsync(int? selectedId)
    {
        var tournaments = await _tournamentService.GetAllAsync();
        return tournaments.Select(t => new SelectListItem
        {
            Value = t.Id.ToString(),
            Text = $"{t.Name} ({t.Date:yyyy-MM-dd}) — місць: {t.Players.Count}/{t.MaxPlayers}",
            Selected = selectedId.HasValue && t.Id == selectedId.Value
        }).ToList();
    }
}