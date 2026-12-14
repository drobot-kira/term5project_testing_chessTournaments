using ChessTournaments.Web.Models;
using ChessTournaments.Web.Options;
using ChessTournaments.Web.Repositories;
using ChessTournaments.Web.Services;
using Moq;
using Xunit;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace ChessTournaments.UnitTests;

public class TournamentServiceTests
{
    private readonly Mock<ITournamentRepository> _tournamentRepoMock;
    private readonly Mock<IPlayerRepository> _playerRepoMock;

    public TournamentServiceTests()
    {
        _tournamentRepoMock = new Mock<ITournamentRepository>();
        _playerRepoMock = new Mock<IPlayerRepository>();
    }

    private TournamentService CreateService(bool allowBulkDelete = false, int maxItems = 50)
    {
        var settings = MsOptions.Create(new TournamentSettings
        {
            DefaultMaxPlayers = 8,
            DefaultMaxRounds = 5,
            AllowBulkDelete = allowBulkDelete,
            MaxItemsPerRequest = maxItems
        });

        return new TournamentService(_tournamentRepoMock.Object, _playerRepoMock.Object, settings);
    }

    [Fact]
    public async Task CreateAsync_ValidTournament_ReturnsSuccessAndTrimsFields()
    {
        // Arrange
        var service = CreateService();
        var tournament = new Tournament
        {
            Name = "  Весняний кубок школи  ",
            Date = DateOnly.FromDateTime(DateTime.Today.AddDays(3)),
            ChiefArbiter = "  Петренко О.І.  ",
            MaxPlayers = 8,
            MaxRounds = 5
        };

        _tournamentRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Tournament>()))
            .ReturnsAsync((Tournament t) =>
            {
                t.Id = 1;
                return t;
            });

        // Act
        var result = await service.CreateAsync(tournament);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.ErrorMessage);
        Assert.NotNull(result.Data);
        Assert.Equal("Весняний кубок школи", result.Data!.Name);
        Assert.Equal("Петренко О.І.", result.Data.ChiefArbiter);
        _tournamentRepoMock.Verify(
            r => r.AddAsync(It.Is<Tournament>(t => t.Name == "Весняний кубок школи" && t.MaxPlayers == 8)),
            Times.Exactly(1));
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(64, 15)]
    public async Task CreateAsync_ExactBoundaryLimits_ReturnsSuccess(int maxPlayers, int maxRounds)
    {
        // Arrange
        var service = CreateService();
        var tournament = new Tournament
        {
            Name = "Граничний турнір",
            Date = DateOnly.FromDateTime(DateTime.Today),
            MaxPlayers = maxPlayers,
            MaxRounds = maxRounds
        };

        _tournamentRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Tournament>()))
            .ReturnsAsync((Tournament t) => t);

        // Act
        var result = await service.CreateAsync(tournament);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        _tournamentRepoMock.Verify(r => r.AddAsync(It.IsAny<Tournament>()), Times.Once);
    }

    [Theory]
    [InlineData(1, 5)]
    [InlineData(65, 5)]
    [InlineData(8, 0)]
    [InlineData(8, 16)]
    public async Task CreateAsync_OutOfRangeLimits_ReturnsFailureWithoutSaving(int maxPlayers, int maxRounds)
    {
        // Arrange
        var service = CreateService();
        var tournament = new Tournament
        {
            Name = "Некоректний турнір",
            Date = DateOnly.FromDateTime(DateTime.Today),
            MaxPlayers = maxPlayers,
            MaxRounds = maxRounds
        };

        // Act
        var result = await service.CreateAsync(tournament);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Null(result.Data);
        Assert.NotNull(result.ErrorMessage);
        _tournamentRepoMock.Verify(r => r.AddAsync(It.IsAny<Tournament>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_PastDate_ReturnsFailure()
    {
        // Arrange
        var service = CreateService();
        var tournament = new Tournament
        {
            Name = "Минулий турнір",
            Date = DateOnly.FromDateTime(DateTime.Today.AddDays(-1)),
            MaxPlayers = 8,
            MaxRounds = 3
        };

        // Act
        var result = await service.CreateAsync(tournament);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("минулому", result.ErrorMessage!);
        _tournamentRepoMock.Verify(r => r.AddAsync(It.IsAny<Tournament>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_MaxPlayersLessThanRegistered_ReturnsFailure()
    {
        // Arrange
        var service = CreateService();
        var existing = new Tournament
        {
            Id = 1,
            Name = "Осінній турнір",
            Date = DateOnly.FromDateTime(DateTime.Today.AddDays(2)),
            MaxPlayers = 8,
            MaxRounds = 5
        };

        _tournamentRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _playerRepoMock.Setup(r => r.CountByTournamentIdAsync(1)).ReturnsAsync(5);

        var updated = new Tournament
        {
            Id = 1,
            Name = "Осінній турнір",
            Date = DateOnly.FromDateTime(DateTime.Today.AddDays(2)),
            MaxPlayers = 4,
            MaxRounds = 5
        };

        // Act
        var result = await service.UpdateAsync(updated);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("зареєстровано 5", result.ErrorMessage!);
        _tournamentRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Tournament>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_MaxPlayersEqualToRegistered_ReturnsSuccess()
    {
        // Arrange
        var service = CreateService();
        var existing = new Tournament
        {
            Id = 1,
            Name = "Осінній турнір",
            Date = DateOnly.FromDateTime(DateTime.Today.AddDays(2)),
            MaxPlayers = 8,
            MaxRounds = 5
        };

        _tournamentRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _playerRepoMock.Setup(r => r.CountByTournamentIdAsync(1)).ReturnsAsync(5);

        var updated = new Tournament
        {
            Id = 1,
            Name = "Осінній турнір (оновлено)",
            Date = DateOnly.FromDateTime(DateTime.Today.AddDays(2)),
            MaxPlayers = 5,
            MaxRounds = 5
        };

        // Act
        var result = await service.UpdateAsync(updated);

        // Assert
        Assert.True(result.IsSuccess);
        _tournamentRepoMock.Verify(
            r => r.UpdateAsync(It.Is<Tournament>(t => t.MaxPlayers == 5)),
            Times.AtMost(1));
        _tournamentRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Tournament>()), Times.Once);
    }

    [Fact]
    public async Task GetPlayersFilteredByClassAsync_GradeOnlyFilter_ReturnsMatchingStudents()
    {
        // Arrange
        var service = CreateService();
        var players = new List<Player>
        {
            new() { Id = 1, FullName = "Іваненко Олег", SchoolClass = "7-А", TournamentId = 1 },
            new() { Id = 2, FullName = "Коваленко Анна", SchoolClass = "7-Б", TournamentId = 1 },
            new() { Id = 3, FullName = "Мельник Денис", SchoolClass = "8-А", TournamentId = 1 }
        };
        _playerRepoMock.Setup(r => r.GetByTournamentIdAsync(1)).ReturnsAsync(players);

        // Act
        var filtered = await service.GetPlayersFilteredByClassAsync(1, "7");

        // Assert
        Assert.NotEmpty(filtered);
        Assert.Equal(2, filtered.Count);
        Assert.Contains(filtered, p => p.SchoolClass == "7-А");
        Assert.DoesNotContain(filtered, p => p.SchoolClass == "8-А");
    }

    [Fact]
    public async Task GetPlayersFilteredByClassAsync_NoMatchingClass_ReturnsEmptyList()
    {
        // Arrange
        var service = CreateService();
        var players = new List<Player>
        {
            new() { Id = 1, FullName = "Іваненко Олег", SchoolClass = "7-А", TournamentId = 1 }
        };
        _playerRepoMock.Setup(r => r.GetByTournamentIdAsync(1)).ReturnsAsync(players);

        // Act
        var filtered = await service.GetPlayersFilteredByClassAsync(1, "11-В");

        // Assert
        Assert.Empty(filtered);
    }

    [Fact]
    public async Task DeleteAllAsync_WhenBulkDeleteDisabled_ThrowsInvalidOperationException()
    {
        // Arrange
        var service = CreateService(allowBulkDelete: false);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteAllAsync());
        Assert.Contains("вимкнено", ex.Message);
        _tournamentRepoMock.Verify(r => r.DeleteAllAsync(), Times.Never);
    }

    [Fact]
    public async Task DeleteAllAsync_WhenBulkDeleteEnabled_CallsRepositoryDeleteAll()
    {
        // Arrange
        var service = CreateService(allowBulkDelete: true);

        // Act
        await service.DeleteAllAsync();

        // Assert
        _tournamentRepoMock.Verify(r => r.DeleteAllAsync(), Times.AtLeastOnce);
    }
}