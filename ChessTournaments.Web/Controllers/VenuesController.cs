using ChessTournaments.Web.Models;
using ChessTournaments.Web.Services;
using ChessTournaments.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace ChessTournaments.Web.Controllers;

public class VenuesController : Controller
{
    private readonly IVenueService _venueService;

    public VenuesController(IVenueService venueService)
    {
        _venueService = venueService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search = null)
    {
        var venues = await _venueService.GetAllAsync(search);
        ViewBag.Search = search;
        return View(venues);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new VenueFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VenueFormViewModel vm)
    {
        var venue = new Venue
        {
            Name = vm.Name ?? string.Empty,
            RoomNumber = vm.RoomNumber ?? string.Empty,
            BoardsCount = vm.BoardsCount
        };

        var result = await _venueService.CreateAsync(venue);
        if (!result.IsSuccess)
        {
            ViewBag.Error = result.ErrorMessage;
            return View(vm);
        }

        TempData["Success"] = $"Локацію '{result.Data!.Name}' успішно додано.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var venue = await _venueService.GetByIdAsync(id);
        if (venue == null)
        {
            TempData["Error"] = $"Локацію з ID {id} не знайдено.";
            return RedirectToAction(nameof(Index));
        }

        var vm = new VenueFormViewModel
        {
            Id = venue.Id,
            Name = venue.Name,
            RoomNumber = venue.RoomNumber,
            BoardsCount = venue.BoardsCount
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VenueFormViewModel vm)
    {
        vm.Id = id;
        var venue = new Venue
        {
            Id = id,
            Name = vm.Name ?? string.Empty,
            RoomNumber = vm.RoomNumber ?? string.Empty,
            BoardsCount = vm.BoardsCount
        };

        var result = await _venueService.UpdateAsync(venue);
        if (!result.IsSuccess)
        {
            ViewBag.Error = result.ErrorMessage;
            return View(vm);
        }

        TempData["Success"] = "Дані локації успішно оновлено.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _venueService.DeleteAsync(id);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Локацію видалено.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAll()
    {
        try
        {
            await _venueService.DeleteAllAsync();
            TempData["Success"] = "Усі локації успішно видалено.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}