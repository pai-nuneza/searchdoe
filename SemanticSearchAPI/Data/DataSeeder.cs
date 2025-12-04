using System.Text.Json;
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

            logger.LogInformation("Starting data seeding with local ML.NET embeddings...");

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
                Content = "A Marvel Studios film featuring Tony Stark, a billionaire engineer who builds powered armor to become Iron Man."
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
            } };

            int successCount = 0;

            foreach (var doc in docs)
            {
                var text = $"{doc.Title}. {doc.Content}";
                float[] vector;

                try
                {
                    logger.LogInformation("Generating local embedding for: {Title}", doc.Title);
                    vector = await embeddingProvider.GetEmbeddingAsync(text);
                    
                    if (vector == null || vector.Length == 0)
                    {
                        logger.LogError("Embedding provider returned empty vector for document '{Title}'. Skipping.", doc.Title);
                        continue;
                    }

                    logger.LogDebug("Successfully generated {Dimension}D embedding for: {Title}", vector.Length, doc.Title);
                    successCount++;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to generate embedding for document '{Title}'. Skipping.", doc.Title);
                    continue;
                }

                var wrapper = new EmbeddingVector { Values = vector };
                try
                {
                    doc.EmbeddingJson = JsonSerializer.Serialize(wrapper);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to serialize embedding for document '{Title}'. Skipping.", doc.Title);
                    continue;
                }
            }

            // Only add documents that have embeddings
            var docsWithEmbeddings = docs.Where(d => !string.IsNullOrEmpty(d.EmbeddingJson)).ToList();
            
            db.Documents.AddRange(docsWithEmbeddings);
            await db.SaveChangesAsync();

            logger.LogInformation("Seeding complete: {Total} documents added with local ML.NET embeddings.", successCount);
        }
    }
}
