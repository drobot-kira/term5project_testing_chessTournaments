using ChessTournaments.Web.Models;
using ChessTournaments.Web.Options;
using ChessTournaments.Web.Repositories;
using ChessTournaments.Web.Services;
using Moq;
using Xunit;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace ChessTournaments.UnitTests;

public class VenueServiceTests
{
    private readonly Mock<IVenueRepository> _venueRepoMock;

    public VenueServiceTests()
    {
        _venueRepoMock = new Mock<IVenueRepository>();
    }

    private VenueService CreateService(bool allowBulkDelete = false, int maxItems = 50)
    {
        var settings = MsOptions.Create(new TournamentSettings
        {
            AllowBulkDelete = allowBulkDelete,
            MaxItemsPerRequest = maxItems
        });

        return new VenueService(_venueRepoMock.Object, settings);
    }

    [Fact]
    public async Task CreateAsync_ValidVenue_TrimsFieldsAndSaves()
    {
        var service = CreateService();
        _venueRepoMock.Setup(r => r.ExistsByNameAsync("Актова зала", null)).ReturnsAsync(false);
        _venueRepoMock.Setup(r => r.AddAsync(It.IsAny<Venue>())).ReturnsAsync((Venue v) =>
        {
            v.Id = 1;
            return v;
        });

        var venue = new Venue
        {
            Name = "  Актова зала  ",
            RoomNumber = "  204-А  ",
            BoardsCount = 12
        };

        var result = await service.CreateAsync(venue);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal("Актова зала", result.Data!.Name);
        Assert.Equal("204-А", result.Data.RoomNumber);
        _venueRepoMock.Verify(
            r => r.AddAsync(It.Is<Venue>(v => v.Name == "Актова зала" && v.RoomNumber == "204-А" && v.BoardsCount == 12)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(32)]
    public async Task CreateAsync_ExactBoundaryBoardsCount_ReturnsSuccess(int boardsCount)
    {
        var service = CreateService();
        _venueRepoMock.Setup(r => r.ExistsByNameAsync(It.IsAny<string>(), null)).ReturnsAsync(false);
        _venueRepoMock.Setup(r => r.AddAsync(It.IsAny<Venue>())).ReturnsAsync((Venue v) => v);

        var venue = new Venue
        {
            Name = "Граничний зал",
            RoomNumber = "101",
            BoardsCount = boardsCount
        };

        var result = await service.CreateAsync(venue);

        Assert.True(result.IsSuccess);
        _venueRepoMock.Verify(r => r.AddAsync(It.IsAny<Venue>()), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(33)]
    public async Task CreateAsync_OutOfRangeBoardsCount_ReturnsFailure(int boardsCount)
    {
        var service = CreateService();
        var venue = new Venue
        {
            Name = "Некоректний зал",
            RoomNumber = "101",
            BoardsCount = boardsCount
        };

        var result = await service.CreateAsync(venue);

        Assert.False(result.IsSuccess);
        Assert.Contains("від 1 до 32", result.ErrorMessage!);
        _venueRepoMock.Verify(r => r.AddAsync(It.IsAny<Venue>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_DuplicateName_ReturnsFailure()
    {
        var service = CreateService();
        _venueRepoMock.Setup(r => r.ExistsByNameAsync("Шаховий клас", null)).ReturnsAsync(true);

        var venue = new Venue
        {
            Name = "Шаховий клас",
            RoomNumber = "102",
            BoardsCount = 8
        };

        var result = await service.CreateAsync(venue);

        Assert.False(result.IsSuccess);
        Assert.Contains("вже існує", result.ErrorMessage!);
        _venueRepoMock.Verify(r => r.AddAsync(It.IsAny<Venue>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_BoardsCountLessThanRequiredCapacity_ReturnsFailure()
    {
        var service = CreateService();
        var existing = new Venue { Id = 1, Name = "Зал", RoomNumber = "105", BoardsCount = 8 };
        _venueRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _venueRepoMock.Setup(r => r.ExistsByNameAsync("Зал", 1)).ReturnsAsync(false);
        _venueRepoMock.Setup(r => r.GetMaxPlayersAcrossTournamentsAsync(1)).ReturnsAsync(10);

        var updated = new Venue { Id = 1, Name = "Зал", RoomNumber = "105", BoardsCount = 4 };

        var result = await service.UpdateAsync(updated);

        Assert.False(result.IsSuccess);
        Assert.Contains("місткість 8", result.ErrorMessage!);
        _venueRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Venue>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_BoardsCountExactRequiredCapacity_ReturnsSuccess()
    {
        var service = CreateService();
        var existing = new Venue { Id = 1, Name = "Зал", RoomNumber = "105", BoardsCount = 8 };
        _venueRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _venueRepoMock.Setup(r => r.ExistsByNameAsync("Зал", 1)).ReturnsAsync(false);
        _venueRepoMock.Setup(r => r.GetMaxPlayersAcrossTournamentsAsync(1)).ReturnsAsync(10);

        var updated = new Venue { Id = 1, Name = "Зал", RoomNumber = "105", BoardsCount = 5 };

        var result = await service.UpdateAsync(updated);

        Assert.True(result.IsSuccess);
        _venueRepoMock.Verify(r => r.UpdateAsync(It.Is<Venue>(v => v.BoardsCount == 5)), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_VenueWithTournaments_ReturnsFailure()
    {
        var service = CreateService();
        var existing = new Venue { Id = 3, Name = "Зал", RoomNumber = "201", BoardsCount = 6 };
        _venueRepoMock.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(existing);
        _venueRepoMock.Setup(r => r.HasTournamentsAsync(3)).ReturnsAsync(true);

        var result = await service.DeleteAsync(3);

        Assert.False(result.IsSuccess);
        Assert.Contains("прив'язані турніри", result.ErrorMessage!);
        _venueRepoMock.Verify(r => r.DeleteAsync(It.IsAny<Venue>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAllAsync_WhenBulkDeleteDisabled_ThrowsInvalidOperationException()
    {
        var service = CreateService(allowBulkDelete: false);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteAllAsync());
        _venueRepoMock.Verify(r => r.DeleteAllAsync(), Times.Never);
    }
}