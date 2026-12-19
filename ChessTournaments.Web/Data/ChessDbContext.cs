using ChessTournaments.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace ChessTournaments.Web.Data;

public class ChessDbContext : DbContext
{
    public ChessDbContext(DbContextOptions<ChessDbContext> options) : base(options)
    {
    }

    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<Tournament> Tournaments => Set<Tournament>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<ChessMatch> Matches => Set<ChessMatch>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Tournament>()
            .HasOne(t => t.Venue)
            .WithMany(v => v.Tournaments)
            .HasForeignKey(t => t.VenueId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Player>()
            .HasOne(p => p.Tournament)
            .WithMany(t => t.Players)
            .HasForeignKey(p => p.TournamentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ChessMatch>()
            .HasOne(m => m.Tournament)
            .WithMany(t => t.Matches)
            .HasForeignKey(m => m.TournamentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ChessMatch>()
            .HasOne(m => m.WhitePlayer)
            .WithMany(p => p.WhiteMatches)
            .HasForeignKey(m => m.WhitePlayerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ChessMatch>()
            .HasOne(m => m.BlackPlayer)
            .WithMany(p => p.BlackMatches)
            .HasForeignKey(m => m.BlackPlayerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}