using ChessTournaments.Web.Models;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

namespace ChessTournaments.UiTests;

public abstract class UiTestBase : IDisposable
{
    protected readonly WebServerFixture Server;
    protected readonly IWebDriver Driver;
    protected readonly WebDriverWait Wait;

    protected UiTestBase(WebServerFixture server)
    {
        Server = server;

        var options = new ChromeOptions();
        options.AddArgument("--window-size=1440,900");

        Driver = new ChromeDriver(options);
        Wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(10))
        {
            PollingInterval = TimeSpan.FromMilliseconds(100)
        };
        Wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
    }

    public void Dispose()
    {
        try
        {
            Driver.Quit();
        }
        finally
        {
            Driver.Dispose();
        }
    }

    protected static string UniqueSuffix() => Guid.NewGuid().ToString("N")[..6];

    protected void GoTo(string relativePath = "/")
    {
        Driver.Navigate().GoToUrl($"{Server.BaseUrl}{relativePath}");
        WaitDocumentReady();
    }

    protected void WaitDocumentReady()
    {
        Wait.Until(d => ((IJavaScriptExecutor)d)
            .ExecuteScript("return document.readyState")?.ToString() == "complete");
    }

    protected void ClickAndWaitForReload(By locator)
    {
        ClickAndWaitForReload(WaitClickable(locator));
    }

    protected void ClickAndWaitForReload(IWebElement element)
    {
        var js = (IJavaScriptExecutor)Driver;
        js.ExecuteScript("window.__pageUnloadMarker = true;");
        element.Click();

        Wait.Until(d =>
        {
            try
            {
                return ((IJavaScriptExecutor)d).ExecuteScript("return window.__pageUnloadMarker;") == null;
            }
            catch (WebDriverException)
            {
                return false;
            }
        });

        WaitDocumentReady();
    }

    protected IWebElement WaitVisible(By locator)
    {
        return Wait.Until(d =>
        {
            var el = d.FindElement(locator);
            return el.Displayed ? el : null;
        })!;
    }

    protected IWebElement WaitClickable(By locator)
    {
        return Wait.Until(d =>
        {
            var el = d.FindElement(locator);
            return el.Displayed && el.Enabled ? el : null;
        })!;
    }

    protected void WaitUrlContains(string fragment)
    {
        Wait.Until(d => d.Url.Contains(fragment, StringComparison.OrdinalIgnoreCase));
    }

    protected void SetInput(By locator, string value)
    {
        var input = WaitVisible(locator);
        input.Clear();
        input.SendKeys(value);
    }

    protected void SetDateInput(By locator, DateOnly date)
    {
        var input = WaitVisible(locator);
        var js = (IJavaScriptExecutor)Driver;
        js.ExecuteScript(
            "arguments[0].value = arguments[1]; arguments[0].dispatchEvent(new Event('change'));",
            input,
            date.ToString("yyyy-MM-dd"));
    }

    protected void SelectByPartialText(By selectLocator, string textFragment)
    {
        var selectElement = new SelectElement(WaitVisible(selectLocator));
        var option = selectElement.Options.First(o =>
            o.Text.Contains(textFragment, StringComparison.OrdinalIgnoreCase));
        selectElement.SelectByValue(option.GetAttribute("value")!);
    }

    protected void SelectByValue(By selectLocator, string value)
    {
        var selectElement = new SelectElement(WaitVisible(selectLocator));
        selectElement.SelectByValue(value);
    }

    protected void CreateVenueViaUi(string name, string roomNumber, int boardsCount = 8)
    {
        GoTo("/Venues/Create");
        SetInput(By.Id("Name"), name);
        SetInput(By.Id("RoomNumber"), roomNumber);
        SetInput(By.Id("BoardsCount"), boardsCount.ToString());

        ClickAndWaitForReload(By.Id("btn-save-venue"));
        WaitVisible(By.Id("alert-success"));
        WaitVisible(By.Id("venues-table"));
    }

    protected string CreateTournamentViaUi(
        string name,
        DateOnly? date = null,
        string arbiter = "Петренко О.І.",
        int maxPlayers = 8,
        int maxRounds = 5,
        string? venueName = null)
    {
        GoTo("/Tournaments/Create");
        SetInput(By.Id("Name"), name);
        SetDateInput(By.Id("Date"), date ?? DateOnly.FromDateTime(DateTime.Today.AddDays(5)));
        SetInput(By.Id("ChiefArbiter"), arbiter);
        if (!string.IsNullOrWhiteSpace(venueName))
        {
            SelectByPartialText(By.Id("VenueId"), venueName);
        }
        SetInput(By.Id("MaxPlayers"), maxPlayers.ToString());
        SetInput(By.Id("MaxRounds"), maxRounds.ToString());

        ClickAndWaitForReload(By.Id("btn-save-tournament"));
        WaitUrlContains("/Tournaments/Details/");
        WaitVisible(By.Id("alert-success"));

        return Driver.Url;
    }

    protected void AddPlayerFromDetailsViaUi(string fullName, string schoolClass, string chessTitle = "1 розряд")
    {
        ClickAndWaitForReload(By.Id("btn-add-player"));
        WaitUrlContains("/Players/Create");

        SetInput(By.Id("FullName"), fullName);
        SetInput(By.Id("SchoolClass"), schoolClass);
        SetInput(By.Id("ChessTitle"), chessTitle);

        ClickAndWaitForReload(By.Id("btn-save-player"));
        WaitUrlContains("/Tournaments/Details/");
        WaitVisible(By.Id("alert-success"));
    }

    protected void RecordMatchFromDetailsViaUi(
        int roundNumber,
        string whitePlayerName,
        string blackPlayerName,
        MatchResult result)
    {
        ClickAndWaitForReload(By.Id("btn-record-match"));
        WaitUrlContains("/Matches/Create");

        SetInput(By.Id("RoundNumber"), roundNumber.ToString());
        SelectByPartialText(By.Id("WhitePlayerId"), whitePlayerName);
        SelectByPartialText(By.Id("BlackPlayerId"), blackPlayerName);
        SelectByValue(By.Id("Result"), ((int)result).ToString());

        ClickAndWaitForReload(By.Id("btn-save-match"));
        WaitUrlContains("/Tournaments/Details/");
        WaitVisible(By.Id("alert-success"));
    }
}