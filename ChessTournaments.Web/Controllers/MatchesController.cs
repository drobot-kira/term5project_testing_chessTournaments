using ChessTournaments.Web.Models;
using ChessTournaments.Web.Services;
using ChessTournaments.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ChessTournaments.Web.Controllers;

public class MatchesController : Controller
{
    private readonly IMatchService _matchService;
    private readonly ITournamentService _tournamentService;

    public MatchesController(
        IMatchService matchService,
        ITournamentService tournamentService)
    {
        _matchService = matchService;
        _tournamentService = tournamentService;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int tournamentId)
    {
        var tournament = await _tournamentService.GetByIdAsync(tournamentId);
        if (tournament == null)
        {
            TempData["Error"] = $"Турнір з ID {tournamentId} не знайдено.";
            return RedirectToAction("Index", "Tournaments");
        }

        var vm = new MatchFormViewModel
        {
            TournamentId = tournament.Id,
            TournamentName = tournament.Name,
            MaxRounds = tournament.MaxRounds,
            RoundNumber = 1,
            Result = MatchResult.WhiteWin,
            Players = BuildPlayersSelectList(tournament.Players)
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MatchFormViewModel vm)
    {
        var match = new ChessMatch
        {
            TournamentId = vm.TournamentId,
            WhitePlayerId = vm.WhitePlayerId,
            BlackPlayerId = vm.BlackPlayerId,
            RoundNumber = vm.RoundNumber,
            Result = vm.Result
        };

        var result = await _matchService.RecordMatchAsync(match);
        if (!result.IsSuccess)
        {
            var tournament = await _tournamentService.GetByIdAsync(vm.TournamentId);
            vm.TournamentName = tournament?.Name ?? string.Empty;
            vm.MaxRounds = tournament?.MaxRounds ?? 1;
            vm.Players = BuildPlayersSelectList(tournament?.Players ?? Enumerable.Empty<Player>());
            ViewBag.Error = result.ErrorMessage;
            return View(vm);
        }

        TempData["Success"] = $"Результат партії (тур №{vm.RoundNumber}) успішно зафіксовано.";
        return RedirectToAction("Details", "Tournaments", new { id = vm.TournamentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int tournamentId)
    {
        var result = await _matchService.DeleteAsync(id);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Партію видалено, турнірну таблицю перераховано.";
        }

        return RedirectToAction("Details", "Tournaments", new { id = tournamentId });
    }

    private static List<SelectListItem> BuildPlayersSelectList(IEnumerable<Player> players)
    {
        return players
            .OrderBy(p => p.FullName)
            .Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = $"{p.FullName} ({p.SchoolClass})"
            })
            .ToList();
    }
}