using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MovieRecommender.Core.Entities;
using MovieRecommender.Core.Interfaces;
using MovieRecommender.Infrastructure.Data;

namespace MovieRecommender.Infrastructure.Seeding;

/// <summary>
/// Seeds the SQLite database with 30 movies and 2 demo users with watch history.
/// Run once at startup if the database is empty.
/// </summary>
public class DatabaseSeeder
{
    private readonly MovieDbContext _db;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(MovieDbContext db, ILogger<DatabaseSeeder> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        // Apply migrations
        await _db.Database.MigrateAsync();

        if (await _db.Movies.AnyAsync())
        {
            _logger.LogInformation("Database already seeded. Skipping.");
            return;
        }

        _logger.LogInformation("Seeding database with movies and users...");

        // Seed movies
        var movies = GetSeedMovies();
        _db.Movies.AddRange(movies);

        // Seed users
        var users = new List<User>
        {
            new() { Name = "Alice Johnson", Email = "alice@example.com" },
            new() { Name = "Bob Smith", Email = "bob@example.com" }
        };
        _db.Users.AddRange(users);

        await _db.SaveChangesAsync();

        // Seed Alice's watch history (sci-fi + thriller fan)
        var alice = await _db.Users.FirstAsync(u => u.Email == "alice@example.com");
        var watchedByAlice = new[]
        {
            ("Inception", 5), ("Interstellar", 5), ("The Matrix", 5),
            ("Arrival", 4), ("Blade Runner 2049", 4)
        };

        foreach (var (title, rating) in watchedByAlice)
        {
            var movie = await _db.Movies.FirstOrDefaultAsync(m => m.Title == title);
            if (movie != null)
            {
                _db.WatchHistories.Add(new WatchHistory
                {
                    UserId = alice.Id,
                    MovieId = movie.Id,
                    UserRating = rating,
                    WatchedAt = DateTime.UtcNow.AddDays(-new Random().Next(1, 90))
                });
            }
        }

        // Seed Bob's watch history (action + drama fan)
        var bob = await _db.Users.FirstAsync(u => u.Email == "bob@example.com");
        var watchedByBob = new[]
        {
            ("The Dark Knight", 5), ("Mad Max: Fury Road", 4), ("John Wick", 4),
            ("The Shawshank Redemption", 5), ("Goodfellas", 5)
        };

        foreach (var (title, rating) in watchedByBob)
        {
            var movie = await _db.Movies.FirstOrDefaultAsync(m => m.Title == title);
            if (movie != null)
            {
                _db.WatchHistories.Add(new WatchHistory
                {
                    UserId = bob.Id,
                    MovieId = movie.Id,
                    UserRating = rating,
                    WatchedAt = DateTime.UtcNow.AddDays(-new Random().Next(1, 90))
                });
            }
        }

        await _db.SaveChangesAsync();
        _logger.LogInformation("Database seeded successfully with {Count} movies", movies.Count);
    }

    private static List<Movie> GetSeedMovies() => new()
    {
        // Sci-Fi
        new Movie { Title = "Inception", Genre = "Sci-Fi,Thriller", Director = "Christopher Nolan",
            Cast = "Leonardo DiCaprio, Joseph Gordon-Levitt, Elliot Page",
            ReleaseYear = 2010, ImdbRating = 8.8, Language = "English",
            Description = "A thief who steals corporate secrets through dream-sharing technology is given the inverse task of planting an idea into the mind of a C.E.O." },
        new Movie { Title = "Interstellar", Genre = "Sci-Fi,Adventure,Drama", Director = "Christopher Nolan",
            Cast = "Matthew McConaughey, Anne Hathaway, Jessica Chastain",
            ReleaseYear = 2014, ImdbRating = 8.7, Language = "English",
            Description = "A team of explorers travel through a wormhole in space in an attempt to ensure humanity's survival." },
        new Movie { Title = "The Matrix", Genre = "Sci-Fi,Action", Director = "Lana Wachowski, Lilly Wachowski",
            Cast = "Keanu Reeves, Laurence Fishburne, Carrie-Anne Moss",
            ReleaseYear = 1999, ImdbRating = 8.7, Language = "English",
            Description = "A computer hacker learns from mysterious rebels about the true nature of his reality and his role in the war against its controllers." },
        new Movie { Title = "Arrival", Genre = "Sci-Fi,Drama,Mystery", Director = "Denis Villeneuve",
            Cast = "Amy Adams, Jeremy Renner, Forest Whitaker",
            ReleaseYear = 2016, ImdbRating = 7.9, Language = "English",
            Description = "A linguist works with the military to communicate with alien lifeforms after twelve mysterious spacecraft appear around the world." },
        new Movie { Title = "Blade Runner 2049", Genre = "Sci-Fi,Drama,Mystery", Director = "Denis Villeneuve",
            Cast = "Ryan Gosling, Harrison Ford, Ana de Armas",
            ReleaseYear = 2017, ImdbRating = 8.0, Language = "English",
            Description = "Young Blade Runner K's discovery of a long-buried secret leads him to track down former Blade Runner Rick Deckard." },
        new Movie { Title = "Ex Machina", Genre = "Sci-Fi,Drama,Thriller", Director = "Alex Garland",
            Cast = "Domhnall Gleeson, Alicia Vikander, Oscar Isaac",
            ReleaseYear = 2014, ImdbRating = 7.7, Language = "English",
            Description = "A programmer is selected to participate in a ground-breaking experiment in synthetic intelligence by evaluating the human qualities of a highly advanced humanoid A.I." },
        new Movie { Title = "Annihilation", Genre = "Sci-Fi,Adventure,Drama", Director = "Alex Garland",
            Cast = "Natalie Portman, Jennifer Jason Leigh, Tessa Thompson",
            ReleaseYear = 2018, ImdbRating = 6.8, Language = "English",
            Description = "A biologist signs up for a dangerous, secret expedition into a mysterious zone where the laws of nature don't apply." },
        new Movie { Title = "Dune", Genre = "Sci-Fi,Adventure,Drama", Director = "Denis Villeneuve",
            Cast = "Timothée Chalamet, Rebecca Ferguson, Oscar Isaac",
            ReleaseYear = 2021, ImdbRating = 8.0, Language = "English",
            Description = "A noble family becomes embroiled in a war for control over the galaxy's most valuable asset while its scion becomes enthralled in a vision of a dark future." },

        // Action/Thriller
        new Movie { Title = "The Dark Knight", Genre = "Action,Crime,Drama", Director = "Christopher Nolan",
            Cast = "Christian Bale, Heath Ledger, Aaron Eckhart",
            ReleaseYear = 2008, ImdbRating = 9.0, Language = "English",
            Description = "When the menace known as the Joker wreaks havoc and chaos on the people of Gotham, Batman must accept one of the greatest psychological and physical tests of his ability to fight injustice." },
        new Movie { Title = "Mad Max: Fury Road", Genre = "Action,Adventure,Sci-Fi", Director = "George Miller",
            Cast = "Tom Hardy, Charlize Theron, Nicholas Hoult",
            ReleaseYear = 2015, ImdbRating = 8.1, Language = "English",
            Description = "In a post-apocalyptic wasteland, a woman rebels against a tyrannical ruler in search for her homeland with the aid of a group of female prisoners, a psychotic worshiper, and a drifter named Max." },
        new Movie { Title = "John Wick", Genre = "Action,Crime,Thriller", Director = "Chad Stahelski",
            Cast = "Keanu Reeves, Michael Nyqvist, Alfie Allen",
            ReleaseYear = 2014, ImdbRating = 7.4, Language = "English",
            Description = "An ex-hitman comes out of retirement to track down the gangsters who killed his dog and stole his car." },
        new Movie { Title = "Mission: Impossible – Fallout", Genre = "Action,Adventure,Thriller", Director = "Christopher McQuarrie",
            Cast = "Tom Cruise, Henry Cavill, Ving Rhames",
            ReleaseYear = 2018, ImdbRating = 7.7, Language = "English",
            Description = "Ethan Hunt and his IMF team, along with some familiar allies, race against time after a mission gone wrong." },
        new Movie { Title = "Heat", Genre = "Action,Crime,Drama", Director = "Michael Mann",
            Cast = "Al Pacino, Robert De Niro, Val Kilmer",
            ReleaseYear = 1995, ImdbRating = 8.3, Language = "English",
            Description = "A group of professional bank robbers start to feel the heat from police when they unknowingly leave a clue at their latest heist." },

        // Drama
        new Movie { Title = "The Shawshank Redemption", Genre = "Drama", Director = "Frank Darabont",
            Cast = "Tim Robbins, Morgan Freeman, Bob Gunton",
            ReleaseYear = 1994, ImdbRating = 9.3, Language = "English",
            Description = "Two imprisoned men bond over a number of years, finding solace and eventual redemption through acts of common decency." },
        new Movie { Title = "Goodfellas", Genre = "Crime,Drama,Biography", Director = "Martin Scorsese",
            Cast = "Ray Liotta, Robert De Niro, Joe Pesci",
            ReleaseYear = 1990, ImdbRating = 8.7, Language = "English",
            Description = "The story of Henry Hill and his life in the mob, covering his relationship with his wife Karen Hill and his mob partners Jimmy Conway and Tommy DeVito." },
        new Movie { Title = "The Godfather", Genre = "Crime,Drama", Director = "Francis Ford Coppola",
            Cast = "Marlon Brando, Al Pacino, James Caan",
            ReleaseYear = 1972, ImdbRating = 9.2, Language = "English",
            Description = "An organized crime dynasty's aging patriarch transfers control of his clandestine empire to his reluctant son." },
        new Movie { Title = "Schindler's List", Genre = "Drama,History,War", Director = "Steven Spielberg",
            Cast = "Liam Neeson, Ralph Fiennes, Ben Kingsley",
            ReleaseYear = 1993, ImdbRating = 9.0, Language = "English",
            Description = "In German-occupied Poland during World War II, industrialist Oskar Schindler gradually becomes concerned for his Jewish workforce after witnessing their persecution by the Nazis." },
        new Movie { Title = "Parasite", Genre = "Drama,Thriller,Comedy", Director = "Bong Joon Ho",
            Cast = "Kang-ho Song, Lee Sun-kyun, Cho Yeo-jeong",
            ReleaseYear = 2019, ImdbRating = 8.5, Language = "Korean",
            Description = "Greed and class discrimination threaten the newly formed symbiotic relationship between the wealthy Park family and the destitute Kim clan." },

        // Thriller/Mystery
        new Movie { Title = "Zodiac", Genre = "Crime,Drama,Mystery", Director = "David Fincher",
            Cast = "Jake Gyllenhaal, Mark Ruffalo, Robert Downey Jr.",
            ReleaseYear = 2007, ImdbRating = 7.7, Language = "English",
            Description = "In the late 1960s/early 1970s, a San Francisco cartoonist becomes an amateur detective obsessed with tracking the Zodiac Killer." },
        new Movie { Title = "Se7en", Genre = "Crime,Drama,Mystery,Thriller", Director = "David Fincher",
            Cast = "Morgan Freeman, Brad Pitt, Kevin Spacey",
            ReleaseYear = 1995, ImdbRating = 8.6, Language = "English",
            Description = "Two detectives, a rookie and a veteran, hunt a serial killer who uses the seven deadly sins as his motives." },
        new Movie { Title = "Prisoners", Genre = "Crime,Drama,Mystery,Thriller", Director = "Denis Villeneuve",
            Cast = "Hugh Jackman, Jake Gyllenhaal, Viola Davis",
            ReleaseYear = 2013, ImdbRating = 8.1, Language = "English",
            Description = "When Keller Dover's daughter and her friend go missing, he takes matters into his own hands as the police pursue multiple leads." },
        new Movie { Title = "Memento", Genre = "Mystery,Thriller", Director = "Christopher Nolan",
            Cast = "Guy Pearce, Carrie-Anne Moss, Joe Pantoliano",
            ReleaseYear = 2000, ImdbRating = 8.4, Language = "English",
            Description = "A man with short-term memory loss attempts to track down his wife's murderer." },

        // Animation
        new Movie { Title = "Spirited Away", Genre = "Animation,Adventure,Family", Director = "Hayao Miyazaki",
            Cast = "Daveigh Chase, Suzanne Pleshette, Miyu Irino",
            ReleaseYear = 2001, ImdbRating = 8.6, Language = "Japanese",
            Description = "During her family's move to the suburbs, a sullen 10-year-old girl wanders into a world ruled by gods, witches, and spirits." },
        new Movie { Title = "Your Name", Genre = "Animation,Drama,Fantasy,Romance", Director = "Makoto Shinkai",
            Cast = "Ryunosuke Kamiki, Mone Kamishiraishi, Masami Nagasawa",
            ReleaseYear = 2016, ImdbRating = 8.4, Language = "Japanese",
            Description = "Two strangers find themselves linked in a bizarre way. When a connection forms, will distance be the only thing to keep them apart?" },

        // Horror
        new Movie { Title = "Get Out", Genre = "Horror,Mystery,Thriller", Director = "Jordan Peele",
            Cast = "Daniel Kaluuya, Allison Williams, Bradley Whitford",
            ReleaseYear = 2017, ImdbRating = 7.7, Language = "English",
            Description = "A young African-American visits his white girlfriend's parents for the weekend, where his uneasiness about their reception of him eventually reaches a boiling point." },
        new Movie { Title = "Hereditary", Genre = "Drama,Horror,Mystery", Director = "Ari Aster",
            Cast = "Toni Collette, Alex Wolff, Milly Shapiro",
            ReleaseYear = 2018, ImdbRating = 7.3, Language = "English",
            Description = "A grieving family is haunted by tragic and disturbing occurrences after the death of their secretive grandmother." },

        // Romance/Drama
        new Movie { Title = "La La Land", Genre = "Comedy,Drama,Music,Romance", Director = "Damien Chazelle",
            Cast = "Ryan Gosling, Emma Stone, John Legend",
            ReleaseYear = 2016, ImdbRating = 8.0, Language = "English",
            Description = "While navigating their careers in Los Angeles, a pianist and an actress fall in love while attempting to reconcile their aspirations for the future." },

        // Adventure
        new Movie { Title = "The Lord of the Rings: The Fellowship of the Ring", Genre = "Adventure,Drama,Fantasy", Director = "Peter Jackson",
            Cast = "Elijah Wood, Ian McKellen, Orlando Bloom",
            ReleaseYear = 2001, ImdbRating = 8.9, Language = "English",
            Description = "A meek Hobbit from the Shire and eight companions set out on a journey to destroy the powerful One Ring and save Middle-earth." },
        new Movie { Title = "Raiders of the Lost Ark", Genre = "Action,Adventure", Director = "Steven Spielberg",
            Cast = "Harrison Ford, Karen Allen, Paul Freeman",
            ReleaseYear = 1981, ImdbRating = 8.4, Language = "English",
            Description = "In 1936, archaeologist and adventurer Indiana Jones is hired by the U.S. government to find the Ark of the Covenant before the Nazis can obtain its awesome powers." },
        new Movie { Title = "Gravity", Genre = "Drama,Sci-Fi,Thriller", Director = "Alfonso Cuarón",
            Cast = "Sandra Bullock, George Clooney, Ed Harris",
            ReleaseYear = 2013, ImdbRating = 7.7, Language = "English",
            Description = "Two astronauts work together to survive after an accident leaves them stranded in space." }
    };
}
