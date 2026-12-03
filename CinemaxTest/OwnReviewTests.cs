using System.Net;
using Cinemax.Controllers;
using Cinemax.Data;
using Cinemax.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CinemaxTest;

[TestClass]
public class OwnReviewTests
{
    private CinemaxFactory factory = null!;
    private HttpClient client = null!;

    [TestInitialize]
    public void Setup()
    {
        factory = new CinemaxFactory();
        client = factory.CreateClient(new WebApplicationFactoryClientOptions {
            AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost")
        });
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Genres.Add(new Genre { GenreId = 1, Name = "Drama" });
        db.Movies.Add(new Movie { MovieId = 1, MovieTitle = "Original", Director = "Director", ReleaseYear = 2024, Duration = 100, GenreId = 1 });
        // "test-user" is who TestAuthenticationHandler signs in as.
        db.Reviews.Add(new Review { ReviewId = 1, ReviewerName = "Me", ReviewMessage = "My own review", MovieId = 1, Rating = 4, UserId = "test-user" });
        db.Reviews.Add(new Review { ReviewId = 2, ReviewerName = "Someone", ReviewMessage = "Someone else's review", MovieId = 1, Rating = 3, UserId = "someone-else" });
        db.Reviews.Add(new Review { ReviewId = 3, ReviewerName = "Old", ReviewMessage = "Review with no owner", MovieId = 1, Rating = 5 });
        db.SaveChanges();
    }

    [TestCleanup]
    public void Cleanup() { client.Dispose(); factory.Dispose(); }

    private void SignIn() => client.DefaultRequestHeaders.Add("X-Test-Role", "Customer");

    [TestMethod]
    public async Task AuthorCanOpenTheirOwnReviewForEditing()
    {
        SignIn();
        Assert.AreEqual(HttpStatusCode.OK, (await client.GetAsync("/Review/Edit/1")).StatusCode);
    }

    [TestMethod]
    public async Task OthersCannotEditOrDeleteReviewsTheyDidNotWrite()
    {
        SignIn();
        foreach (var id in new[] { 2, 3 })
        {
            Assert.AreEqual(HttpStatusCode.Forbidden, (await client.GetAsync($"/Review/Edit/{id}")).StatusCode, $"edit {id}");
            var delete = await client.PostAsync($"/Review/Delete/{id}", new FormUrlEncodedContent(new Dictionary<string, string>()));
            Assert.AreEqual(HttpStatusCode.Forbidden, delete.StatusCode, $"delete {id}");
        }
    }

    [TestMethod]
    public async Task YourReviewsListsOnlyYourOwn()
    {
        SignIn();
        var page = await client.GetStringAsync("/Review/Mine");
        StringAssert.Contains(page, "My own review");
        Assert.IsFalse(page.Contains("Someone else&#x27;s review") || page.Contains("Someone else's review"));
        Assert.IsFalse(page.Contains("Review with no owner"));
    }

    [TestMethod]
    public async Task YourReviewsNeedsSignIn()
    {
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await client.GetAsync("/Review/Mine")).StatusCode);
    }

    [TestMethod]
    public async Task VisitorsMustSignInToAddTmdbMovies()
    {
        var form = new FormUrlEncodedContent(new Dictionary<string, string> { ["tmdbId"] = "1" });
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await client.PostAsync("/Search/Open", form)).StatusCode);
    }

    [TestMethod]
    public async Task SignedInVisitorsStillNeedTheFormTokenToAddTmdbMovies()
    {
        SignIn();
        var form = new FormUrlEncodedContent(new Dictionary<string, string> { ["tmdbId"] = "1" });
        Assert.AreEqual(HttpStatusCode.BadRequest, (await client.PostAsync("/Search/Open", form)).StatusCode);
    }

    [TestMethod]
    public async Task StatusPageOpenedDirectlyShowsNotFound()
    {
        var response = await client.GetAsync("/Home/Status");
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        StringAssert.Contains(await response.Content.ReadAsStringAsync(), "Page not found");
    }
}

[TestClass]
public class SearchGenreTests
{
    [TestMethod]
    public void SearchOnlyOffersGenresWithMatches()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var db = new ApplicationDbContext(options);
        db.Genres.AddRange(new Genre { GenreId = 1, Name = "Action" }, new Genre { GenreId = 2, Name = "Drama" }, new Genre { GenreId = 3, Name = "Comedy" });
        db.Movies.AddRange(
            new Movie { MovieId = 1, MovieTitle = "Fast Cars", Director = "A", ReleaseYear = 2020, Duration = 100, GenreId = 1 },
            new Movie { MovieId = 2, MovieTitle = "Quiet Days", Director = "B", ReleaseYear = 2021, Duration = 100, GenreId = 2 });
        db.SaveChanges();
        var controller = new MovieController(db);

        controller.Index(q: "quiet");
        var names = ((List<Genre>)controller.ViewBag.Genres).Select(g => g.Name).ToList();
        CollectionAssert.AreEqual(new[] { "Drama" }, names);

        controller.Index();
        Assert.AreEqual(3, ((List<Genre>)controller.ViewBag.Genres).Count, "without a search every genre is offered");
    }
}

[TestClass]
public class MigrationTests
{
    // Runs every migration on a real SQLite database and checks nothing in the model is missing from them,
    // so the live database upgrades cleanly when the app starts.
    [TestMethod]
    public void MigrationsMatchTheModel()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        using var db = new ApplicationDbContext(options);
        db.Database.Migrate();
        Assert.IsFalse(db.Database.HasPendingModelChanges());
        Assert.AreEqual(0, db.Reviews.Count(r => r.UserId == "nobody"));
    }
}
