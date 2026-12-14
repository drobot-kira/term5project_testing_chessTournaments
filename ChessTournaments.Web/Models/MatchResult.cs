using System.ComponentModel.DataAnnotations;

namespace ChessTournaments.Web.Models;

public enum MatchResult
{
    [Display(Name = "Перемога білих (1 - 0)")]
    WhiteWin = 1,

    [Display(Name = "Перемога чорних (0 - 1)")]
    BlackWin = 2,

    [Display(Name = "Нічия (0.5 - 0.5)")]
    Draw = 3
}