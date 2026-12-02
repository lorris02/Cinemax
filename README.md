# Cinemax

Ever spent two hours on a movie that wasn't worth it? Cinemax lets you look up a movie and see what people actually think before you press play.

🌐 **Try it live:** [cinemax.jonathanilori.xyz](https://cinemax.jonathanilori.xyz)

![Cinemax home page with a featured movie and popular titles](docs/screenshot.jpg)

## What you can do

- **Browse 300 movies** with real posters and data from TMDB, and filter by genre
- **Search** by title, director or cast, and get results from TMDB for anything not on the site yet
- **Open any movie** to see its plot, cast, scores and reviews
- **Read reviews** from TMDB members next to reviews posted on Cinemax
- **Sign up** with email confirmation and password reset
- **Write your own reviews** once you're signed in
- **Admins** can add movies, manage entries and moderate reviews

## Under the hood

- ASP.NET Core MVC, Entity Framework Core and SQLite
- ASP.NET Core Identity for accounts
- Server-side validation and protected forms
- 51 automated tests (MSTest) covering permissions, request security, email flows and the TMDB client

## Run locally

Requires .NET 9. Cinemax uses SQLite and creates `cinemax.db` the first time it runs. To store it somewhere else, set `ConnectionStrings__DefaultConnection`.

```sh
dotnet run --project Cinemax
dotnet test Cinemax.sln
```

Set `Tmdb__ApiKey` privately to load 24 popular movies on the first run and turn on TMDB search for administrators. Without it, movies can still be added by hand.

Account emails go through [Resend](https://resend.com). Set `Email__ResendApiKey` and `Email__From` (a sender on a domain verified in Resend). Without a key, emails are written to the app log, so you can confirm accounts locally.

Google and GitHub sign-in are optional. Configure their client IDs and secrets using `Authentication__Google__ClientId`, `Authentication__Google__ClientSecret`, `Authentication__GitHub__ClientId`, and `Authentication__GitHub__ClientSecret`. Supply credentials privately.

To create the administrator, set `Admin__Email` and `Admin__Password` privately before the first run. Public registration grants no administrator access, even with the same email address. Email confirmation is off until email delivery is set up.

## Credits

Movie data and images come from [TMDB](https://www.themoviedb.org/). This product uses the TMDB API but is not endorsed or certified by TMDB.

## License

MIT, see [LICENSE](LICENSE).

---

[GitHub](https://github.com/lorris02) • [Portfolio](https://jonathanilori.com/) • [Email](mailto:ilorijonathan947@gmail.com)
