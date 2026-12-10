using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SemanticSearchAPI.Embedding;
using SemanticSearchAPI.Models;

namespace SemanticSearchAPI.Data
{
    public class DataSeeder
    {
        public static async Task SeedAsync(AppDbContext db, IEmbeddingProvider embeddingProvider, ILogger<DataSeeder> logger)
        {
            if (await db.Documents.AnyAsync())
            {
                logger.LogInformation("Documents table already contains data; skipping seeding.");
                return;
            }

            logger.LogInformation("Generating embeddings for sample documents.");

            var docs = new List<Document>
        {
            new Document
            {
                Title = "What is semantic search?",
                Content = "Semantic search tries to understand the meaning behind words instead of just matching keywords."
            },
            new Document
            {
                Title = "Introduction to ASP.NET Core",
                Content = "ASP.NET Core is a cross-platform, high-performance framework for building modern web APIs and web apps."
            },
            new Document
            {
                Title = "Entity Framework Core basics",
                Content = "EF Core is an ORM that lets .NET developers work with a database using strongly-typed .NET objects."
            },

            // --- FAMILY MOVIES ---
            new Document
            {
                Title = "Toy Story (family movie)",
                Content = "A popular animated family movie about toys that come to life when people are not around."
            },
            new Document
            {
                Title = "Finding Nemo (family movie)",
                Content = "An animated film about a clownfish searching for his missing son in the ocean."
            },
            new Document
            {
                Title = "The Lion King",
                Content = "A classic animated film about a young lion prince overcoming challenges to become king."
            },

            // --- MARVEL STUDIOS - GENERAL ---
            new Document
            {
                Title = "Marvel Studios overview",
                Content = "Marvel Studios produces superhero films and shared-universe stories featuring iconic characters such as Iron Man, Thor, Hulk, and Captain America."
            },
            new Document
            {
                Title = "Marvel Cinematic Universe (MCU)",
                Content = "The MCU is a shared universe of interconnected superhero films like Iron Man, Captain America, Thor, The Avengers, and more."
            },
            new Document
            {
                Title = "Avengers team summary",
                Content = "The Avengers are a team of superheroes including Iron Man, Captain America, Thor, Hulk, Black Widow, and Hawkeye."
            },

            // --- IRON MAN SPECIFIC ---
            new Document
            {
                Title = "Iron Man (2008 movie)",
                Content = "A Marvel Studios film featuring Tony Stark, a billionaire engineer who builds powered armor to become the hero Iron Man."
            },
            new Document
            {
                Title = "Tony Stark character bio",
                Content = "Tony Stark is a genius billionaire who creates advanced powered armor suits, eventually becoming Iron Man and a founding member of the Avengers."
            },
            new Document
            {
                Title = "Iron Man suits and technology",
                Content = "Tony Stark designs various Iron Man suits with advanced weapons, flight systems, and AI assistance from JARVIS."
            },

            // --- OTHER MCU MOVIES ---
            new Document
            {
                Title = "Captain America: The First Avenger",
                Content = "A Marvel film about Steve Rogers, a soldier enhanced with super-soldier serum who becomes Captain America."
            },
            new Document
            {
                Title = "Thor (2011 movie)",
                Content = "A Marvel Studios film following Thor, the Norse god of thunder, as he learns humility and fights to protect the realms."
            },
            new Document
            {
                Title = "The Avengers (2012 movie)",
                Content = "Earth's mightiest heroes join forces to stop Loki and an alien invasion in Marvel's crossover film The Avengers."
            },

            // --- NON-MARVEL SUPERHERO MOVIES (for contrast) ---
            new Document
            {
                Title = "Man of Steel",
                Content = "A DC superhero movie about Superman discovering his origins and protecting Earth from General Zod."
            },
            new Document
            {
                Title = "The Dark Knight",
                Content = "A critically acclaimed Batman film featuring Batman's battle against the Joker in Gotham City."
            },

            // --- SIMPLE CONCEPTS ---
            new Document
            {
                Title = "Simple words: apple and banana",
                Content = "Apple and banana are common fruits. Apples are crunchy; bananas are soft and sweet."
            },
            new Document
            {
                Title = "Pets: cats and dogs",
                Content = "Cats and dogs are common household pets with different behaviors and care needs."
            },
            new Document
            {
                Title = "How to boil an egg",
                Content = "To boil an egg, place eggs in boiling water for a few minutes depending on desired yolk firmness."
            },
            new Document
            {
                Title = "Colors: red, blue, green",
                Content = "Primary and common colors used in design and art: red, blue, and green each convey different moods."
            },
            new Document
            {
                Title = "Sports: soccer basics",
                Content = "Soccer is a team sport where players try to score goals by getting the ball into the opponent's net."
            },

            // Support articles include near-neighbors for evaluating ranking.
            new Document
            {
                Title = "Recover an account with backup codes",
                Content = "Use a recovery code to sign in when your authenticator device is unavailable. Each code works once."
            },
            new Document
            {
                Title = "Set up an authenticator app",
                Content = "Scan the QR code to register your phone for two-factor authentication. Save the recovery codes before closing setup."
            },
            new Document
            {
                Title = "Reset a forgotten password",
                Content = "Request a password reset link from the sign-in page. The link expires after thirty minutes."
            },
            new Document
            {
                Title = "Update a payment card",
                Content = "Open Billing settings and replace the saved credit card before your next subscription renewal."
            },
            new Document
            {
                Title = "Download a billing invoice",
                Content = "Open Billing history, choose a paid invoice, and download the PDF for your records."
            },
            new Document
            {
                Title = "Cancel automatic renewal",
                Content = "Manage your subscription and turn off automatic renewal. Your paid access continues until the end of the current billing period."
            },
            new Document
            {
                Title = "Understand a duplicate card charge",
                Content = "A temporary card authorization can appear next to a completed payment. Contact billing support if both charges settle."
            },
            new Document
            {
                Title = "Export account data as CSV",
                Content = "Use the export action to download a spreadsheet of your workspace records. Large exports may take a few minutes."
            },
            new Document
            {
                Title = "Restore a deleted workspace",
                Content = "An administrator can restore a workspace from the trash within thirty days. Permanent deletion removes its records."
            },
            new Document
            {
                Title = "Invite a teammate to a workspace",
                Content = "Send an invitation by email and choose the member's role. The invitation expires after seven days."
            },
            new Document
            {
                Title = "Resolve SQLite database locking",
                Content = "For SQLITE_BUSY or database is locked errors, shorten write transactions and configure a busy timeout."
            },
            new Document
            {
                Title = "Back up a SQLite database",
                Content = "Make a consistent backup using the SQLite backup API or VACUUM INTO. Verify the backup before restoring it."
            },
            new Document
            {
                Title = "Troubleshoot HTTP 429 responses",
                Content = "An API returns HTTP 429 when a client exceeds its rate limit. Follow Retry-After and retry with backoff."
            },
            new Document
            {
                Title = "Troubleshoot HTTP 401 responses",
                Content = "An HTTP 401 response usually indicates a missing or expired access token. Check the Authorization header and token audience."
            },
            new Document
            {
                Title = "Diagnose a slow HTTP request",
                Content = "Trace the request through the application and database. Inspect latency, timeouts, and slow queries."
            },
            new Document
            {
                Title = "Vector similarity with cosine distance",
                Content = "Cosine similarity compares the direction of an embedding vector with another vector. It is often used to rank search results."
            },
            new Document
            {
                Title = "The Incredibles (family movie)",
                Content = "An animated film about a superhero family that keeps its powers secret while trying to live an ordinary life."
            },
            new Document
            {
                Title = "Bruce Wayne character bio",
                Content = "Bruce Wayne is a billionaire philanthropist who protects Gotham City as Batman."
            },
            new Document
            {
                Title = "Spider-Man character bio",
                Content = "Peter Parker is a student who gains spider-like abilities and becomes a masked superhero in New York."
            },
            new Document
            {
                Title = "Cooking rice on the stovetop",
                Content = "Rinse the rice, simmer it in water with a covered pot, and let it rest before fluffing."
            }
        };

            var modelId = embeddingProvider.ModelId;
            foreach (var doc in docs)
            {
                var vector = await embeddingProvider.GetEmbeddingAsync($"{doc.Title}. {doc.Content}");
                doc.EmbeddingJson = EmbeddingVector.Serialize(modelId, vector);
            }

            db.Documents.AddRange(docs);
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} sample documents.", docs.Count);
        }

        public static async Task RefreshEmbeddingsAsync(AppDbContext db, IEmbeddingProvider provider, ILogger logger)
        {
            var modelId = provider.ModelId;
            var documents = await db.Documents.AsNoTracking().ToListAsync();
            var refreshed = 0;
            foreach (var document in documents)
            {
                if (EmbeddingVector.ReadCurrent(document.EmbeddingJson, modelId) is not null)
                    continue;

                var values = await provider.GetEmbeddingAsync($"{document.Title}. {document.Content}");
                var json = EmbeddingVector.Serialize(modelId, values);
                refreshed += await db.Documents
                    .Where(row => row.Id == document.Id && row.EmbeddingJson == document.EmbeddingJson
                        && row.Title == document.Title && row.Content == document.Content)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.EmbeddingJson, json));
            }

            if (refreshed > 0)
                logger.LogInformation("Refreshed embeddings for {Count} existing documents.", refreshed);
        }
    }
}
