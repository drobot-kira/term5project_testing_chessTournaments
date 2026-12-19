using ChessTournaments.Web.Data;
using ChessTournaments.Web.Options;
using ChessTournaments.Web.Repositories;
using ChessTournaments.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace ChessTournaments.Web;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddControllersWithViews();

        builder.Services.Configure<TournamentSettings>(
            builder.Configuration.GetSection(TournamentSettings.SectionName));

        builder.Services.AddDbContext<ChessDbContext>(options =>
            options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
                              ?? "Data Source=chess_tournaments.db"));

        builder.Services.AddScoped<IVenueRepository, VenueRepository>();
        builder.Services.AddScoped<ITournamentRepository, TournamentRepository>();
        builder.Services.AddScoped<IPlayerRepository, PlayerRepository>();
        builder.Services.AddScoped<IMatchRepository, MatchRepository>();

        builder.Services.AddScoped<IVenueService, VenueService>();
        builder.Services.AddScoped<ITournamentService, TournamentService>();
        builder.Services.AddScoped<IPlayerService, PlayerService>();
        builder.Services.AddScoped<IMatchService, MatchService>();

        var app = builder.Build();

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Database.EnsureCreated();
        }

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
        }

        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthorization();

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Tournaments}/{action=Index}/{id?}");

        app.Run();
    }
}