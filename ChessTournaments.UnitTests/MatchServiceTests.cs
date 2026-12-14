using ChessTournaments.Web.Models;
using ChessTournaments.Web.Repositories;
using ChessTournaments.Web.Services;
using Moq;
using Xunit;

namespace ChessTournaments.UnitTests;

public class MatchServiceTests
{
    private readonly Mock<IMatchRepository> _matchRepoMock;
    private readonly Mock<ITournamentRepository> _tournamentRepoMock;
    private readonly Mock<IPlayerRepository> _playerRepoMock;
    private readonly MatchService _service;

    public MatchServiceTests()
    {
        _matchRepoMock = new Mock<IMatchRepository>();
        _tournamentRepoMock = new Mock<ITournamentRepository>();
        _playerRepoMock = new Mock<IPlayerRepository>();
        _service = new MatchService(
            _matchRepoMock.Object,
            _tournamentRepoMock.Object,
            _playerRepoMock.Object);
    }

    private void SetupValidTournamentAndPlayers(int tournamentId = 1, int maxRounds = 5)
    {
        _tournamentRepoMock
            .Setup(r => r.GetByIdAsync(tournamentId))
            .ReturnsAsync(new Tournament { Id = tournamentId, Name = "Шкільний кубок", MaxRounds = maxRounds });

        _playerRepoMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(new Player { Id = 10, FullName = "Гравець Білі", SchoolClass = "7-А", TournamentId = tournamentId });

        _playerRepoMock
            .Setup(r => r.GetByIdAsync(20))
            .ReturnsAsync(new Player { Id = 20, FullName = "Гравець Чорні", SchoolClass = "7-Б", TournamentId = tournamentId });

        _matchRepoMock
            .Setup(r => r.AddAsync(It.IsAny<ChessMatch>()))
            .ReturnsAsync((ChessMatch m) => m);
    }

    [Fact]
    public async Task RecordMatchAsync_ValidMatch_ReturnsSuccessAndSaves()
    {
        // Arrange
        SetupValidTournamentAndPlayers();
        var match = new ChessMatch
        {
            TournamentId = 1,
            WhitePlayerId = 10,
            BlackPlayerId = 20,
            RoundNumber = 1,
            Result = MatchResult.WhiteWin
        };

        // Act
        var result = await _service.RecordMatchAsync(match);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal(MatchResult.WhiteWin, result.Data!.Result);
        _matchRepoMock.Verify(
            r => r.AddAsync(It.Is<ChessMatch>(m => m.WhitePlayerId == 10 && m.BlackPlayerId == 20 && m.RoundNumber == 1)),
            Times.Exactly(1));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public async Task RecordMatchAsync_BoundaryRoundNumbers_ReturnsSuccess(int roundNumber)
    {
        // Arrange
        SetupValidTournamentAndPlayers(maxRounds: 5);
        var match = new ChessMatch
        {
            TournamentId = 1,
            WhitePlayerId = 10,
            BlackPlayerId = 20,
            RoundNumber = roundNumber,
            Result = MatchResult.Draw
        };

        // Act
        var result = await _service.RecordMatchAsync(match);

        // Assert
        Assert.True(result.IsSuccess);
        _matchRepoMock.Verify(r => r.AddAsync(It.IsAny<ChessMatch>()), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task RecordMatchAsync_OutOfRangeRoundNumbers_ReturnsFailure(int roundNumber)
    {
        // Arrange
        SetupValidTournamentAndPlayers(maxRounds: 5);
        var match = new ChessMatch
        {
            TournamentId = 1,
            WhitePlayerId = 10,
            BlackPlayerId = 20,
            RoundNumber = roundNumber,
            Result = MatchResult.BlackWin
        };

        // Act
        var result = await _service.RecordMatchAsync(match);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("від 1 до 5", result.ErrorMessage!);
        _matchRepoMock.Verify(r => r.AddAsync(It.IsAny<ChessMatch>()), Times.Never);
    }

    [Fact]
    public async Task RecordMatchAsync_SamePlayerForWhiteAndBlack_ReturnsFailure()
    {
        // Arrange
        SetupValidTournamentAndPlayers();
        var match = new ChessMatch
        {
            TournamentId = 1,
            WhitePlayerId = 10,
            BlackPlayerId = 10,
            RoundNumber = 1,
            Result = MatchResult.WhiteWin
        };

        // Act
        var result = await _service.RecordMatchAsync(match);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("сам із собою", result.ErrorMessage!);
        _matchRepoMock.Verify(r => r.AddAsync(It.IsAny<ChessMatch>()), Times.Never);
    }

    [Fact]
    public async Task RecordMatchAsync_PlayersFromDifferentTournaments_ReturnsFailure()
    {
        // Arrange
        _tournamentRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new Tournament { Id = 1, Name = "Т1", MaxRounds = 5 });
        _playerRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(new Player { Id = 10, FullName = "П1", SchoolClass = "7-А", TournamentId = 1 });
        _playerRepoMock.Setup(r => r.GetByIdAsync(20)).ReturnsAsync(new Player { Id = 20, FullName = "П2", SchoolClass = "7-Б", TournamentId = 2 });

        var match = new ChessMatch
        {
            TournamentId = 1,
            WhitePlayerId = 10,
            BlackPlayerId = 20,
            RoundNumber = 1,
            Result = MatchResult.WhiteWin
        };

        // Act
        var result = await _service.RecordMatchAsync(match);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("належати до обраного турніру", result.ErrorMessage!);
        _matchRepoMock.Verify(r => r.AddAsync(It.IsAny<ChessMatch>()), Times.Never);
    }

    [Fact]
    public async Task RecordMatchAsync_PlayerAlreadyPlayedInRound_ReturnsFailure()
    {
        // Arrange
        SetupValidTournamentAndPlayers();
        _matchRepoMock.Setup(r => r.HasPlayerPlayedInRoundAsync(1, 2, 10)).ReturnsAsync(true);

        var match = new ChessMatch
        {
            TournamentId = 1,
            WhitePlayerId = 10,
            BlackPlayerId = 20,
            RoundNumber = 2,
            Result = MatchResult.WhiteWin
        };

        // Act
        var result = await _service.RecordMatchAsync(match);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("вже зіграв партію у турі №2", result.ErrorMessage!);
        _matchRepoMock.Verify(r => r.AddAsync(It.IsAny<ChessMatch>()), Times.Never);
    }

    [Fact]
    public async Task RecordMatchAsync_PairAlreadyPlayedInTournament_ReturnsFailure()
    {
        // Arrange
        SetupValidTournamentAndPlayers();
        _matchRepoMock.Setup(r => r.HavePlayersPlayedEachOtherAsync(1, 10, 20)).ReturnsAsync(true);

        var match = new ChessMatch
        {
            TournamentId = 1,
            WhitePlayerId = 10,
            BlackPlayerId = 20,
            RoundNumber = 3,
            Result = MatchResult.Draw
        };

        // Act
        var result = await _service.RecordMatchAsync(match);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("вже зіграла між собою", result.ErrorMessage!);
        _matchRepoMock.Verify(r => r.AddAsync(It.IsAny<ChessMatch>()), Times.Never);
    }

    [Fact]
    public async Task GetStandingsAsync_MultipleMatches_CalculatesPointsAndRanksCorrectly()
    {
        // Arrange
        var players = new List<Player>
        {
            new() { Id = 1, FullName = "Антоненко А.", SchoolClass = "8-А", TournamentId = 1 },
            new() { Id = 2, FullName = "Сидоренко С.", SchoolClass = "8-Б", TournamentId = 1 },
            new() { Id = 3, FullName = "Коваленко К.", SchoolClass = "9-А", TournamentId = 1 },
            new() { Id = 4, FullName = "Мельник М.", SchoolClass = "9-Б", TournamentId = 1 }
        };

        var matches = new List<ChessMatch>
        {
            new() { Id = 1, TournamentId = 1, WhitePlayerId = 1, BlackPlayerId = 3, RoundNumber = 1, Result = MatchResult.Draw },
            new() { Id = 2, TournamentId = 1, WhitePlayerId = 1, BlackPlayerId = 4, RoundNumber = 2, Result = MatchResult.Draw },
            new() { Id = 3, TournamentId = 1, WhitePlayerId = 2, BlackPlayerId = 4, RoundNumber = 1, Result = MatchResult.WhiteWin },
            new() { Id = 4, TournamentId = 1, WhitePlayerId = 3, BlackPlayerId = 2, RoundNumber = 2, Result = MatchResult.WhiteWin }
        };

        _playerRepoMock.Setup(r => r.GetByTournamentIdAsync(1)).ReturnsAsync(players);
        _matchRepoMock.Setup(r => r.GetByTournamentIdAsync(1)).ReturnsAsync(matches);

        // Act
        var standings = await _service.GetStandingsAsync(1);

        // Assert
        Assert.NotEmpty(standings);
        Assert.Equal(4, standings.Count);

        Assert.Equal("Коваленко К.", standings[0].PlayerName);
        Assert.Equal(1, standings[0].Rank);
        Assert.Equal(1.5, standings[0].Points);

        Assert.Equal("Сидоренко С.", standings[1].PlayerName);
        Assert.Equal("Антоненко А.", standings[2].PlayerName);
        Assert.Equal(standings[1].Points, standings[2].Points);
        Assert.NotEqual(standings[1].Wins, standings[2].Wins);

        Assert.Equal("Мельник М.", standings[3].PlayerName);
        Assert.Equal(0.5, standings[3].Points);
    }

    [Fact]
    public async Task GetStandingsAsync_NoPlayersInTournament_ReturnsEmptyStandings()
    {
        // Arrange
        _playerRepoMock.Setup(r => r.GetByTournamentIdAsync(99)).ReturnsAsync(new List<Player>());
        _matchRepoMock.Setup(r => r.GetByTournamentIdAsync(99)).ReturnsAsync(new List<ChessMatch>());

        // Act
        var standings = await _service.GetStandingsAsync(99);

        // Assert
        Assert.Empty(standings);
    }
}