using ChessTournaments.Web.Models;
using OpenQA.Selenium;
using Xunit;

namespace ChessTournaments.UiTests;

[Collection("UiTests")]
public class ComplexUiTests : UiTestBase
{
    public ComplexUiTests(WebServerFixture server) : base(server)
    {
    }

    [Fact]
    public void FullTournamentFlow_CalculatesStandingsAndHighlightsLeader()
    {
        var suffix = UniqueSuffix();
        var leader = $"Лідер Коваленко {suffix}";
        var middle = $"Середняк Мельник {suffix}";
        var outsider = $"Учасник Бондар {suffix}";

        CreateTournamentViaUi($"Великий кубок {suffix}", maxPlayers: 6, maxRounds: 5);

        AddPlayerFromDetailsViaUi(leader, "9-А", "1 розряд");
        AddPlayerFromDetailsViaUi(middle, "8-Б", "2 розряд");
        AddPlayerFromDetailsViaUi(outsider, "7-А", "3 розряд");

        RecordMatchFromDetailsViaUi(1, leader, outsider, MatchResult.WhiteWin);

        RecordMatchFromDetailsViaUi(2, leader, middle, MatchResult.Draw);

        var rows = Driver.FindElements(By.CssSelector("#standings-table tbody tr"));
        Assert.Equal(3, rows.Count);

        Assert.Contains(leader, rows[0].Text);
        Assert.Equal("1.5", rows[0].FindElement(By.CssSelector(".standing-points")).Text.Trim());
        Assert.NotEmpty(rows[0].FindElements(By.CssSelector(".badge-gold")));

        Assert.Contains(middle, rows[1].Text);
        Assert.Equal("0.5", rows[1].FindElement(By.CssSelector(".standing-points")).Text.Trim());

        Assert.Contains(outsider, rows[2].Text);
        Assert.Equal("0", rows[2].FindElement(By.CssSelector(".standing-points")).Text.Trim());
    }

    [Fact]
    public void PlayerRegistration_EnforcesUniqueNameAndMaxPlayersLimit()
    {
        var suffix = UniqueSuffix();
        var firstPlayer = $"Сидоренко Артем {suffix}";
        var secondPlayer = $"Ткаченко Марія {suffix}";
        var thirdPlayer = $"Зайвий Гравець {suffix}";

        var detailsUrl = CreateTournamentViaUi($"Малий турнір {suffix}", maxPlayers: 2, maxRounds: 3);
        AddPlayerFromDetailsViaUi(firstPlayer, "6-А");

        ClickAndWaitForReload(By.Id("btn-add-player"));
        SetInput(By.Id("FullName"), firstPlayer);
        SetInput(By.Id("SchoolClass"), "6-Б");
        ClickAndWaitForReload(By.Id("btn-save-player"));
        Assert.Contains("вже зареєстрований", WaitVisible(By.Id("alert-error")).Text);

        Driver.Navigate().GoToUrl(detailsUrl);
        WaitDocumentReady();
        AddPlayerFromDetailsViaUi(secondPlayer, "6-Б");
        Assert.Equal("2 / 2", WaitVisible(By.Id("stat-players")).Text);

        ClickAndWaitForReload(By.Id("btn-add-player"));
        SetInput(By.Id("FullName"), thirdPlayer);
        SetInput(By.Id("SchoolClass"), "7-А");
        ClickAndWaitForReload(By.Id("btn-save-player"));

        Assert.Contains("максимальної кількості учасників (2)", WaitVisible(By.Id("alert-error")).Text);
    }

    [Fact]
    public void MatchRecording_ValidatesRulesAndRecalculatesStandingsAfterDelete()
    {
        var suffix = UniqueSuffix();
        var playerA = $"Білий Гравець {suffix}";
        var playerB = $"Чорний Гравець {suffix}";

        var detailsUrl = CreateTournamentViaUi($"Тест партій {suffix}", maxPlayers: 4, maxRounds: 3);
        AddPlayerFromDetailsViaUi(playerA, "10-А");
        AddPlayerFromDetailsViaUi(playerB, "10-Б");

        ClickAndWaitForReload(By.Id("btn-record-match"));
        SetInput(By.Id("RoundNumber"), "1");
        SelectByPartialText(By.Id("WhitePlayerId"), playerA);
        SelectByPartialText(By.Id("BlackPlayerId"), playerA);
        ClickAndWaitForReload(By.Id("btn-save-match"));
        Assert.Contains("сам із собою", WaitVisible(By.Id("alert-error")).Text);

        Driver.Navigate().GoToUrl(detailsUrl);
        WaitDocumentReady();
        RecordMatchFromDetailsViaUi(1, playerA, playerB, MatchResult.WhiteWin);

        var leaderRow = Driver.FindElements(By.CssSelector("#standings-table tbody tr")).First();
        Assert.Contains(playerA, leaderRow.Text);
        Assert.Equal("1", leaderRow.FindElement(By.CssSelector(".standing-points")).Text.Trim());

        ClickAndWaitForReload(By.Id("btn-record-match"));
        SetInput(By.Id("RoundNumber"), "2");
        SelectByPartialText(By.Id("WhitePlayerId"), playerB);
        SelectByPartialText(By.Id("BlackPlayerId"), playerA);
        ClickAndWaitForReload(By.Id("btn-save-match"));
        Assert.Contains("вже зіграла між собою", WaitVisible(By.Id("alert-error")).Text);

        Driver.Navigate().GoToUrl(detailsUrl);
        WaitDocumentReady();
        ClickAndWaitForReload(By.CssSelector("#tournament-matches-table .btn-delete-match"));

        Assert.Contains("Партію видалено", WaitVisible(By.Id("alert-success")).Text);
        Assert.True(WaitVisible(By.Id("tournament-matches-empty")).Displayed);

        var pointsAfterDelete = Driver.FindElements(By.CssSelector("#standings-table .standing-points"))
            .Select(el => el.Text.Trim())
            .ToList();
        Assert.All(pointsAfterDelete, p => Assert.Equal("0", p));
    }

    [Fact]
    public void ClassFilterAndCrossPagePlayerSearch_WorkConsistently()
    {
        var suffix = UniqueSuffix();
        var tournamentName = $"Шкільна ліга {suffix}";
        var p7a = $"Учень СьомийА {suffix}";
        var p7b = $"Учень СьомийБ {suffix}";
        var p9a = $"Учень ДевятийА {suffix}";

        CreateTournamentViaUi(tournamentName, maxPlayers: 6);
        AddPlayerFromDetailsViaUi(p7a, "7-А");
        AddPlayerFromDetailsViaUi(p7b, "7б");
        AddPlayerFromDetailsViaUi(p9a, "9-А");

        SetInput(By.Id("school-class-filter"), "7");
        ClickAndWaitForReload(By.Id("btn-filter-class"));

        var filteredParallel = WaitVisible(By.Id("tournament-players-table")).Text;
        Assert.Contains(p7a, filteredParallel);
        Assert.Contains(p7b, filteredParallel);
        Assert.DoesNotContain(p9a, filteredParallel);

        SetInput(By.Id("school-class-filter"), "7-А");
        ClickAndWaitForReload(By.Id("btn-filter-class"));

        var filteredExact = WaitVisible(By.Id("tournament-players-table")).Text;
        Assert.Contains(p7a, filteredExact);
        Assert.DoesNotContain(p7b, filteredExact);

        ClickAndWaitForReload(By.Id("btn-reset-class"));
        Assert.Contains(p9a, WaitVisible(By.Id("tournament-players-table")).Text);

        ClickAndWaitForReload(By.Id("nav-players"));
        WaitUrlContains("/Players");

        SetInput(By.Id("player-search-input"), p9a);
        ClickAndWaitForReload(By.Id("player-search-btn"));

        var playersRegistryText = WaitVisible(By.Id("players-table")).Text;
        Assert.Contains(p9a, playersRegistryText);
        Assert.DoesNotContain(p7a, playersRegistryText);

        ClickAndWaitForReload(By.LinkText(tournamentName));
        WaitUrlContains("/Tournaments/Details/");
        Assert.Equal(tournamentName, WaitVisible(By.Id("tournament-title")).Text);
    }

    [Fact]
    public void PlayerWithMatches_CannotBeDeletedOrTransferred_WhileFreePlayerCanBeTransferred()
    {
        var suffix = UniqueSuffix();
        var tournament1Name = $"Турнір Перший {suffix}";
        var tournament2Name = $"Турнір Другий {suffix}";
        var activePlayer1 = $"Активний Перший {suffix}";
        var activePlayer2 = $"Активний Другий {suffix}";
        var freePlayer = $"Вільний Учасник {suffix}";

        var t2Url = CreateTournamentViaUi(tournament2Name, maxPlayers: 4);
        var t1Url = CreateTournamentViaUi(tournament1Name, maxPlayers: 4);

        AddPlayerFromDetailsViaUi(activePlayer1, "8-А");
        AddPlayerFromDetailsViaUi(activePlayer2, "8-Б");
        AddPlayerFromDetailsViaUi(freePlayer, "8-В");

        RecordMatchFromDetailsViaUi(1, activePlayer1, activePlayer2, MatchResult.Draw);

        var activeRow = Driver.FindElements(By.CssSelector("#tournament-players-table tbody tr"))
            .Single(r => r.Text.Contains(activePlayer1));
        ClickAndWaitForReload(activeRow.FindElement(By.CssSelector(".btn-delete-player")));
        Assert.Contains("зіграні партії", WaitVisible(By.Id("alert-error")).Text);

        activeRow = Driver.FindElements(By.CssSelector("#tournament-players-table tbody tr"))
            .Single(r => r.Text.Contains(activePlayer1));
        ClickAndWaitForReload(activeRow.FindElement(By.CssSelector(".btn-edit-player")));
        WaitUrlContains("/Players/Edit/");

        SelectByPartialText(By.Id("TournamentId"), tournament2Name);
        ClickAndWaitForReload(By.Id("btn-save-player"));
        Assert.Contains("вже зіграв партії", WaitVisible(By.Id("alert-error")).Text);

        Driver.Navigate().GoToUrl(t1Url);
        WaitDocumentReady();
        var freeRow = Driver.FindElements(By.CssSelector("#tournament-players-table tbody tr"))
            .Single(r => r.Text.Contains(freePlayer));
        ClickAndWaitForReload(freeRow.FindElement(By.CssSelector(".btn-edit-player")));
        WaitUrlContains("/Players/Edit/");

        SelectByPartialText(By.Id("TournamentId"), tournament2Name);
        ClickAndWaitForReload(By.Id("btn-save-player"));

        WaitUrlContains("/Tournaments/Details/");
        Assert.Contains("оновлено", WaitVisible(By.Id("alert-success")).Text);
        Assert.Equal(tournament2Name, WaitVisible(By.Id("tournament-title")).Text);
        Assert.Contains(freePlayer, WaitVisible(By.Id("tournament-players-table")).Text);

        Driver.Navigate().GoToUrl(t1Url);
        WaitDocumentReady();
        Assert.DoesNotContain(freePlayer, WaitVisible(By.Id("tournament-players-table")).Text);
        Assert.Equal("2 / 4", WaitVisible(By.Id("stat-players")).Text);

        Driver.Navigate().GoToUrl(t2Url);
        WaitDocumentReady();
        Assert.Equal("1 / 4", WaitVisible(By.Id("stat-players")).Text);
    }

    [Fact]
    public void VenueAssignment_EnforcesCapacityDateConflictAndDeleteProtection()
    {
        var suffix = UniqueSuffix();
        var venueName = $"Малий зал {suffix}";
        var tournamentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(10));
        var tournament1Name = $"Кубок Залу Перший {suffix}";
        var tournament2Name = $"Кубок Залу Другий {suffix}";

        CreateVenueViaUi(venueName, "205-А", boardsCount: 2);

        GoTo("/Tournaments/Create");
        SetInput(By.Id("Name"), tournament1Name);
        SetDateInput(By.Id("Date"), tournamentDate);
        SetInput(By.Id("ChiefArbiter"), "Сидоренко П.В.");
        SelectByPartialText(By.Id("VenueId"), venueName);
        SetInput(By.Id("MaxPlayers"), "6");
        SetInput(By.Id("MaxRounds"), "3");
        ClickAndWaitForReload(By.Id("btn-save-tournament"));

        Assert.Contains("вміщує максимум 4", WaitVisible(By.Id("alert-error")).Text);

        SetInput(By.Id("MaxPlayers"), "4");
        ClickAndWaitForReload(By.Id("btn-save-tournament"));

        WaitUrlContains("/Tournaments/Details/");
        Assert.Contains(venueName, WaitVisible(By.Id("stat-venue")).Text);

        GoTo("/Tournaments/Create");
        SetInput(By.Id("Name"), tournament2Name);
        SetDateInput(By.Id("Date"), tournamentDate);
        SelectByPartialText(By.Id("VenueId"), venueName);
        SetInput(By.Id("MaxPlayers"), "4");
        SetInput(By.Id("MaxRounds"), "3");
        ClickAndWaitForReload(By.Id("btn-save-tournament"));

        Assert.Contains("вже зайнята", WaitVisible(By.Id("alert-error")).Text);

        ClickAndWaitForReload(By.Id("nav-venues"));
        WaitVisible(By.Id("venues-table"));
        var venueRow = Driver.FindElements(By.CssSelector("#venues-table tbody tr"))
            .Single(r => r.Text.Contains(venueName));
        ClickAndWaitForReload(venueRow.FindElement(By.CssSelector(".btn-delete-venue")));

        Assert.Contains("прив'язані турніри", WaitVisible(By.Id("alert-error")).Text);

        ClickAndWaitForReload(By.Id("nav-tournaments"));
        WaitVisible(By.Id("tournaments-table"));
        var tournamentRow = Driver.FindElements(By.CssSelector("#tournaments-table tbody tr"))
            .Single(r => r.Text.Contains(tournament1Name));
        ClickAndWaitForReload(tournamentRow.FindElement(By.CssSelector(".btn-delete")));

        Assert.Contains("видалено", WaitVisible(By.Id("alert-success")).Text);

        ClickAndWaitForReload(By.Id("nav-venues"));
        WaitVisible(By.Id("venues-table"));
        venueRow = Driver.FindElements(By.CssSelector("#venues-table tbody tr"))
            .Single(r => r.Text.Contains(venueName));
        ClickAndWaitForReload(venueRow.FindElement(By.CssSelector(".btn-delete-venue")));

        Assert.Contains("Локацію видалено", WaitVisible(By.Id("alert-success")).Text);
        Assert.DoesNotContain(venueName, WaitVisible(By.Id("venues-table")).Text);
    }
}