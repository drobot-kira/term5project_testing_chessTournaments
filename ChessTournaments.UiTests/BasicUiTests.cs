using OpenQA.Selenium;
using Xunit;

namespace ChessTournaments.UiTests;

[Collection("UiTests")]
public class BasicUiTests : UiTestBase
{
    public BasicUiTests(WebServerFixture server) : base(server)
    {
    }

    [Fact]
    public void CreateTournament_ValidData_RedirectsToDetailsAndShowsStats()
    {
        var tournamentName = $"Весняний кубок {UniqueSuffix()}";
        var tournamentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(7));

        GoTo("/");
        ClickAndWaitForReload(By.Id("btn-create-tournament"));
        WaitUrlContains("/Tournaments/Create");

        SetInput(By.Id("Name"), tournamentName);
        SetDateInput(By.Id("Date"), tournamentDate);
        SetInput(By.Id("ChiefArbiter"), "Іваненко С.П.");
        SetInput(By.Id("MaxPlayers"), "6");
        SetInput(By.Id("MaxRounds"), "4");
        ClickAndWaitForReload(By.Id("btn-save-tournament"));

        WaitUrlContains("/Tournaments/Details/");
        var successAlert = WaitVisible(By.Id("alert-success")).Text;

        Assert.Contains(tournamentName, successAlert);
        Assert.Equal(tournamentName, WaitVisible(By.Id("tournament-title")).Text);
        Assert.Equal(tournamentDate.ToString("yyyy-MM-dd"), WaitVisible(By.Id("stat-date")).Text);
        Assert.Equal("Іваненко С.П.", WaitVisible(By.Id("stat-arbiter")).Text);
        Assert.Equal("0 / 6", WaitVisible(By.Id("stat-players")).Text);
        Assert.Contains("4 тур.", WaitVisible(By.Id("stat-rounds")).Text);
    }

    [Fact]
    public void CreateTournament_InvalidDateAndPlayerLimit_ShowsValidationErrors()
    {
        GoTo("/Tournaments/Create");

        SetInput(By.Id("Name"), $"Некоректний турнір {UniqueSuffix()}");
        SetDateInput(By.Id("Date"), DateOnly.FromDateTime(DateTime.Today.AddDays(-2)));
        SetInput(By.Id("MaxPlayers"), "8");
        SetInput(By.Id("MaxRounds"), "5");
        ClickAndWaitForReload(By.Id("btn-save-tournament"));

        var pastDateError = WaitVisible(By.Id("alert-error")).Text;
        Assert.Contains("минулому", pastDateError);

        SetDateInput(By.Id("Date"), DateOnly.FromDateTime(DateTime.Today.AddDays(3)));
        SetInput(By.Id("MaxPlayers"), "1");
        ClickAndWaitForReload(By.Id("btn-save-tournament"));

        var limitError = WaitVisible(By.Id("alert-error")).Text;
        Assert.Contains("від 2 до 64", limitError);
        Assert.Contains("/Tournaments/Create", Driver.Url, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EditAndDeleteTournament_UpdatesDetailsAndRemovesFromList()
    {
        var originalName = $"Кубок початковий {UniqueSuffix()}";
        var updatedName = $"Кубок оновлений {UniqueSuffix()}";

        CreateTournamentViaUi(originalName, arbiter: "Старий Суддя");

        ClickAndWaitForReload(By.Id("btn-edit-tournament"));
        WaitUrlContains("/Tournaments/Edit/");

        SetInput(By.Id("Name"), updatedName);
        SetInput(By.Id("ChiefArbiter"), "Новий Суддя");
        ClickAndWaitForReload(By.Id("btn-save-tournament"));

        WaitUrlContains("/Tournaments/Details/");
        Assert.Contains("оновлено", WaitVisible(By.Id("alert-success")).Text);
        Assert.Equal(updatedName, WaitVisible(By.Id("tournament-title")).Text);
        Assert.Equal("Новий Суддя", WaitVisible(By.Id("stat-arbiter")).Text);

        ClickAndWaitForReload(By.Id("btn-back-tournaments"));
        WaitVisible(By.Id("tournaments-table"));

        var row = Driver.FindElements(By.CssSelector("#tournaments-table tbody tr"))
            .Single(r => r.Text.Contains(updatedName));
        ClickAndWaitForReload(row.FindElement(By.CssSelector(".btn-delete")));

        Assert.Contains("видалено", WaitVisible(By.Id("alert-success")).Text);
        Assert.DoesNotContain(updatedName, WaitVisible(By.Id("tournaments-table")).Text);
    }

    [Fact]
    public void SearchTournaments_FiltersByNameAndResetsList()
    {
        var tag = UniqueSuffix();
        var alphaTournament = $"Альфа-Шахи-{tag}";
        var betaTournament = $"Бета-Гамбіт-{tag}";

        CreateTournamentViaUi(alphaTournament);
        CreateTournamentViaUi(betaTournament);

        GoTo("/");
        SetInput(By.Id("tournament-search-input"), $"Альфа-Шахи-{tag}");
        ClickAndWaitForReload(By.Id("tournament-search-btn"));

        var filteredText = WaitVisible(By.Id("tournaments-table")).Text;
        Assert.Contains(alphaTournament, filteredText);
        Assert.DoesNotContain(betaTournament, filteredText);

        ClickAndWaitForReload(By.Id("tournament-search-reset"));
        var fullText = WaitVisible(By.Id("tournaments-table")).Text;
        Assert.Contains(alphaTournament, fullText);
        Assert.Contains(betaTournament, fullText);
    }

    [Fact]
    public void RegisterPlayer_ValidData_NormalizesSchoolClassAndUpdatesCount()
    {
        var suffix = UniqueSuffix();
        var playerName = $"Коваленко Іван {suffix}";

        CreateTournamentViaUi($"Турнір гравця {suffix}", maxPlayers: 4);
        AddPlayerFromDetailsViaUi(playerName, schoolClass: "7б", chessTitle: "КМС");

        var playersTableText = WaitVisible(By.Id("tournament-players-table")).Text;
        Assert.Contains(playerName, playersTableText);
        Assert.Contains("7-Б", playersTableText);
        Assert.Contains("КМС", playersTableText);
        Assert.Equal("1 / 4", WaitVisible(By.Id("stat-players")).Text);
    }

    [Fact]
    public void RegisterPlayer_OutOfRangeSchoolClass_ShowsErrorMessage()
    {
        var suffix = UniqueSuffix();
        var invalidPlayerName = $"Помилковий Учень {suffix}";

        CreateTournamentViaUi($"Турнір валідації {suffix}", maxPlayers: 4);
        ClickAndWaitForReload(By.Id("btn-add-player"));
        WaitUrlContains("/Players/Create");

        SetInput(By.Id("FullName"), invalidPlayerName);
        SetInput(By.Id("SchoolClass"), "12-А");
        ClickAndWaitForReload(By.Id("btn-save-player"));

        var errorText = WaitVisible(By.Id("alert-error")).Text;
        Assert.Contains("від 1 до 11", errorText);
        Assert.Contains("/Players/Create", Driver.Url, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DeleteAllTournaments_WhenDisabled_ShowsErrorAndKeepsData()
    {
        var tournamentName = $"Захищений турнір {UniqueSuffix()}";
        CreateTournamentViaUi(tournamentName);

        GoTo("/");
        ClickAndWaitForReload(By.Id("btn-delete-all-tournaments"));

        var errorText = WaitVisible(By.Id("alert-error")).Text;
        Assert.Contains("вимкнено в конфігурації", errorText);
        Assert.Contains(tournamentName, WaitVisible(By.Id("tournaments-table")).Text);
    }

    [Fact]
    public void CreateEditAndDeleteVenue_ValidatesBoardsLimitAndUpdatesTable()
    {
        var originalName = $"Шаховий клас {UniqueSuffix()}";
        var updatedName = $"Актова зала {UniqueSuffix()}";

        GoTo("/Venues");
        ClickAndWaitForReload(By.Id("btn-create-venue"));
        WaitUrlContains("/Venues/Create");

        SetInput(By.Id("Name"), originalName);
        SetInput(By.Id("RoomNumber"), "105");
        SetInput(By.Id("BoardsCount"), "0");
        ClickAndWaitForReload(By.Id("btn-save-venue"));

        Assert.Contains("від 1 до 32", WaitVisible(By.Id("alert-error")).Text);

        SetInput(By.Id("BoardsCount"), "6");
        ClickAndWaitForReload(By.Id("btn-save-venue"));

        Assert.Contains(originalName, WaitVisible(By.Id("alert-success")).Text);
        var tableText = WaitVisible(By.Id("venues-table")).Text;
        Assert.Contains(originalName, tableText);
        Assert.Contains("6 (до 12 уч.)", tableText);

        var row = Driver.FindElements(By.CssSelector("#venues-table tbody tr"))
            .Single(r => r.Text.Contains(originalName));
        ClickAndWaitForReload(row.FindElement(By.CssSelector(".btn-edit-venue")));
        WaitUrlContains("/Venues/Edit/");

        SetInput(By.Id("Name"), updatedName);
        SetInput(By.Id("RoomNumber"), "301-Б");
        SetInput(By.Id("BoardsCount"), "10");
        ClickAndWaitForReload(By.Id("btn-save-venue"));

        Assert.Contains("оновлено", WaitVisible(By.Id("alert-success")).Text);
        var updatedTableText = WaitVisible(By.Id("venues-table")).Text;
        Assert.Contains(updatedName, updatedTableText);
        Assert.Contains("10 (до 20 уч.)", updatedTableText);

        var updatedRow = Driver.FindElements(By.CssSelector("#venues-table tbody tr"))
            .Single(r => r.Text.Contains(updatedName));
        ClickAndWaitForReload(updatedRow.FindElement(By.CssSelector(".btn-delete-venue")));

        Assert.Contains("видалено", WaitVisible(By.Id("alert-success")).Text);
        Assert.DoesNotContain(updatedName, WaitVisible(By.Id("venues-table")).Text);
    }
}