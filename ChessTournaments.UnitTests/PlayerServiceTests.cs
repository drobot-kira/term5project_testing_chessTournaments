using ChessTournaments.Web.Models;
using ChessTournaments.Web.Options;
using ChessTournaments.Web.Repositories;
using ChessTournaments.Web.Services;
using Moq;
using Xunit;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace ChessTournaments.UnitTests;

public class PlayerServiceTests
{
    private readonly Mock<IPlayerRepository> _playerRepoMock;
    private readonly Mock<ITournamentRepository> _tournamentRepoMock;
    private readonly Mock<IMatchRepository> _matchRepoMock;

    public PlayerServiceTests()
    {
        _playerRepoMock = new Mock<IPlayerRepository>();
        _tournamentRepoMock = new Mock<ITournamentRepository>();
        _matchRepoMock = new Mock<IMatchRepository>();
    }

    private PlayerService CreateService(bool allowBulkDelete = false)
    {
        var settings = MsOptions.Create(new TournamentSettings
        {
            AllowBulkDelete = allowBulkDelete,
            MaxItemsPerRequest = 50
        });

        return new PlayerService(
            _playerRepoMock.Object,
            _tournamentRepoMock.Object,
            _matchRepoMock.Object,
            settings);
    }

    [Fact]
    public async Task CreateAsync_ValidPlayer_NormalizesClassAndSaves()
    {
        // Arrange
        var service = CreateService();
        var tournament = new Tournament { Id = 1, Name = "Кубок", MaxPlayers = 4 };
        _tournamentRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(tournament);
        _playerRepoMock.Setup(r => r.CountByTournamentIdAsync(1)).ReturnsAsync(1);
        _playerRepoMock.Setup(r => r.ExistsByNameInTournamentAsync(1, "Коваленко Іван", null)).ReturnsAsync(false);
        _playerRepoMock.Setup(r => r.AddAsync(It.IsAny<Player>())).ReturnsAsync((Player p) => p);

        var rawInputClass = "7б";
        var player = new Player
        {
            FullName = "  Коваленко Іван  ",
            SchoolClass = rawInputClass,
            ChessTitle = "1 розряд",
            TournamentId = 1
        };

        // Act
        var result = await service.CreateAsync(player);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.NotEqual(rawInputClass, result.Data!.SchoolClass);
        Assert.Equal("7-Б", result.Data.SchoolClass);
        _playerRepoMock.Verify(
            r => r.AddAsync(It.Is<Player>(p => p.FullName == "Коваленко Іван" && p.SchoolClass == "7-Б")),
            Times.Exactly(1));
    }

    [Theory]
    [InlineData("1а", "1-А")]
    [InlineData("11-Б", "11-Б")]
    [InlineData(" 6 в ", "6-В")]
    public async Task CreateAsync_BoundarySchoolGrades_NormalizesAndSucceeds(string inputClass, string expectedNormalized)
    {
        // Arrange
        var service = CreateService();
        _tournamentRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new Tournament { Id = 1, Name = "Кубок", MaxPlayers = 8 });
        _playerRepoMock.Setup(r => r.CountByTournamentIdAsync(1)).ReturnsAsync(0);
        _playerRepoMock.Setup(r => r.ExistsByNameInTournamentAsync(1, It.IsAny<string>(), null)).ReturnsAsync(false);
        _playerRepoMock.Setup(r => r.AddAsync(It.IsAny<Player>())).ReturnsAsync((Player p) => p);

        var player = new Player
        {
            FullName = "Тестовий Учень",
            SchoolClass = inputClass,
            TournamentId = 1
        };

        // Act
        var result = await service.CreateAsync(player);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(expectedNormalized, result.Data!.SchoolClass);
    }

    [Theory]
    [InlineData("0-А")]
    [InlineData("12-А")]
    [InlineData("77")]
    [InlineData("")]
    public async Task CreateAsync_InvalidSchoolClass_ReturnsFailure(string invalidClass)
    {
        // Arrange
        var service = CreateService();
        var player = new Player
        {
            FullName = "Тестовий Учень",
            SchoolClass = invalidClass,
            TournamentId = 1
        };

        // Act
        var result = await service.CreateAsync(player);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.NotNull(result.ErrorMessage);
        _playerRepoMock.Verify(r => r.AddAsync(It.IsAny<Player>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_LastFreeSlotInTournament_ReturnsSuccess()
    {
        // Arrange
        var service = CreateService();
        _tournamentRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new Tournament { Id = 1, Name = "Малий турнір", MaxPlayers = 3 });
        _playerRepoMock.Setup(r => r.CountByTournamentIdAsync(1)).ReturnsAsync(2);
        _playerRepoMock.Setup(r => r.ExistsByNameInTournamentAsync(1, "Сидоренко Макс", null)).ReturnsAsync(false);
        _playerRepoMock.Setup(r => r.AddAsync(It.IsAny<Player>())).ReturnsAsync((Player p) => p);

        var player = new Player
        {
            FullName = "Сидоренко Макс",
            SchoolClass = "9-А",
            TournamentId = 1
        };

        // Act
        var result = await service.CreateAsync(player);

        // Assert
        Assert.True(result.IsSuccess);
        _playerRepoMock.Verify(r => r.AddAsync(It.IsAny<Player>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_TournamentAtExactMaxCapacity_ReturnsFailure()
    {
        // Arrange
        var service = CreateService();
        _tournamentRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new Tournament { Id = 1, Name = "Малий турнір", MaxPlayers = 3 });
        _playerRepoMock.Setup(r => r.CountByTournamentIdAsync(1)).ReturnsAsync(3);

        var player = new Player
        {
            FullName = "Зайвий Учасник",
            SchoolClass = "9-А",
            TournamentId = 1
        };

        // Act
        var result = await service.CreateAsync(player);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("максимальної кількості учасників (3)", result.ErrorMessage!);
        _playerRepoMock.Verify(r => r.AddAsync(It.IsAny<Player>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_DuplicateNameInSameTournament_ReturnsFailure()
    {
        // Arrange
        var service = CreateService();
        _tournamentRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new Tournament { Id = 1, Name = "Кубок", MaxPlayers = 8 });
        _playerRepoMock.Setup(r => r.CountByTournamentIdAsync(1)).ReturnsAsync(1);
        _playerRepoMock.Setup(r => r.ExistsByNameInTournamentAsync(1, "Коваленко Іван", null)).ReturnsAsync(true);

        var player = new Player
        {
            FullName = "Коваленко Іван",
            SchoolClass = "8-Б",
            TournamentId = 1
        };

        // Act
        var result = await service.CreateAsync(player);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("вже зареєстрований", result.ErrorMessage!);
        _playerRepoMock.Verify(r => r.AddAsync(It.IsAny<Player>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_TransferPlayerWithPlayedMatches_ReturnsFailure()
    {
        // Arrange
        var service = CreateService();
        var existing = new Player { Id = 10, FullName = "Петренко Олег", SchoolClass = "8-А", TournamentId = 1 };

        _playerRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(existing);
        _tournamentRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(new Tournament { Id = 2, Name = "Інший турнір", MaxPlayers = 8 });
        _matchRepoMock.Setup(r => r.HasPlayerMatchesAsync(10)).ReturnsAsync(true);

        var updated = new Player { Id = 10, FullName = "Петренко Олег", SchoolClass = "8-А", TournamentId = 2 };

        // Act
        var result = await service.UpdateAsync(updated);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("вже зіграв партії", result.ErrorMessage!);
        _playerRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Player>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_TransferPlayerWithoutMatchesToFreeTournament_ReturnsSuccess()
    {
        // Arrange
        var service = CreateService();
        var existing = new Player { Id = 10, FullName = "Петренко Олег", SchoolClass = "8-А", TournamentId = 1 };

        _playerRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(existing);
        _tournamentRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(new Tournament { Id = 2, Name = "Інший турнір", MaxPlayers = 4 });
        _matchRepoMock.Setup(r => r.HasPlayerMatchesAsync(10)).ReturnsAsync(false);
        _playerRepoMock.Setup(r => r.CountByTournamentIdAsync(2)).ReturnsAsync(1);
        _playerRepoMock.Setup(r => r.ExistsByNameInTournamentAsync(2, "Петренко Олег", 10)).ReturnsAsync(false);

        var updated = new Player { Id = 10, FullName = "Петренко Олег", SchoolClass = "8-А", TournamentId = 2 };

        // Act
        var result = await service.UpdateAsync(updated);

        // Assert
        Assert.True(result.IsSuccess);
        _playerRepoMock.Verify(
            r => r.UpdateAsync(It.Is<Player>(p => p.Id == 10 && p.TournamentId == 2)),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_PlayerWithMatches_ReturnsFailure()
    {
        // Arrange
        var service = CreateService();
        var existing = new Player { Id = 5, FullName = "Іванов Петро", SchoolClass = "7-А", TournamentId = 1 };

        _playerRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(existing);
        _matchRepoMock.Setup(r => r.HasPlayerMatchesAsync(5)).ReturnsAsync(true);

        // Act
        var result = await service.DeleteAsync(5);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("зіграні партії", result.ErrorMessage!);
        _playerRepoMock.Verify(r => r.DeleteAsync(It.IsAny<Player>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAllAsync_WhenBulkDeleteDisabled_ThrowsInvalidOperationException()
    {
        // Arrange
        var service = CreateService(allowBulkDelete: false);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteAllAsync());
        _playerRepoMock.Verify(r => r.DeleteAllAsync(), Times.Never);
    }
}