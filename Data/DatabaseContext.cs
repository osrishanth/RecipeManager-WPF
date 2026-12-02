using System.Data;
using System.IO;
using Microsoft.Data.Sqlite;
using RecipeManager.Models;

namespace RecipeManager.Data;

public class DatabaseContext
{
    private static readonly string DbDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), 
        "RecipeManager");
    
    public static readonly string DbPath = Path.Combine(DbDirectory, "recipemanager.db");

    public static string ConnectionString => $"Data Source={DbPath}";

    public static void InitializeDatabase()
    {
        if (!Directory.Exists(DbDirectory))
        {
            Directory.CreateDirectory(DbDirectory);
        }

        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var pragmaCmd = connection.CreateCommand();
        pragmaCmd.CommandText = "PRAGMA foreign_keys = ON;";
        pragmaCmd.ExecuteNonQuery();

        CreateTables(connection);
        SeedInitialData(connection);
        FixLegacyVideoUrls(connection);
    }

    private static void FixLegacyVideoUrls(SqliteConnection connection)
    {
        try
        {
            var updateSql = @"
                UPDATE Recipes 
                SET YouTubeUrl = 'https://www.youtube.com/watch?v=w2z5bL8l2t4' 
                WHERE (YouTubeUrl LIKE '%results?search_query%' OR YouTubeUrl IS NULL OR YouTubeUrl = '') 
                  AND (RecipeName LIKE '%Potato%' OR RecipeName LIKE '%Aloo%');

                UPDATE Recipes
                SET YouTubeUrl = 'https://www.youtube.com/watch?v=sv3TXMSv6Lw'
                WHERE (YouTubeUrl LIKE '%results?search_query%' OR YouTubeUrl IS NULL OR YouTubeUrl = '')
                  AND RecipeName LIKE '%Pizza%';

                UPDATE Recipes
                SET YouTubeUrl = 'https://www.youtube.com/watch?v=L6yX6Oxy_VU'
                WHERE (YouTubeUrl LIKE '%results?search_query%' OR YouTubeUrl IS NULL OR YouTubeUrl = '')
                  AND RecipeName LIKE '%Burger%';

                UPDATE Recipes
                SET YouTubeUrl = 'https://www.youtube.com/watch?v=w2z5bL8l2t4'
                WHERE YouTubeUrl LIKE '%results?search_query%';";

            using var cmd = connection.CreateCommand();
            cmd.CommandText = updateSql;
            cmd.ExecuteNonQuery();
        }
        catch
        {
            // Ignore
        }
    }

    private static void CreateTables(SqliteConnection connection)
    {
        var sql = @"
            CREATE TABLE IF NOT EXISTS Recipes (
                RecipeId INTEGER PRIMARY KEY AUTOINCREMENT,
                RecipeName TEXT NOT NULL,
                Description TEXT,
                ImagePath TEXT,
                Cuisine TEXT,
                Category TEXT,
                PreparationTime INTEGER NOT NULL DEFAULT 15,
                CookingTime INTEGER NOT NULL DEFAULT 30,
                Servings INTEGER NOT NULL DEFAULT 4,
                Difficulty INTEGER NOT NULL DEFAULT 1,
                YouTubeUrl TEXT,
                IsFavorite INTEGER NOT NULL DEFAULT 0,
                DietaryTags TEXT,
                CookingTips TEXT,
                CreatedAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Ingredients (
                IngredientId INTEGER PRIMARY KEY AUTOINCREMENT,
                IngredientName TEXT NOT NULL UNIQUE,
                DefaultUnit TEXT,
                IngredientCategory INTEGER NOT NULL DEFAULT 6
            );

            CREATE TABLE IF NOT EXISTS RecipeIngredients (
                RecipeIngredientId INTEGER PRIMARY KEY AUTOINCREMENT,
                RecipeId INTEGER NOT NULL,
                IngredientId INTEGER NOT NULL,
                Quantity REAL NOT NULL DEFAULT 1,
                Unit TEXT,
                FOREIGN KEY (RecipeId) REFERENCES Recipes(RecipeId) ON DELETE CASCADE,
                FOREIGN KEY (IngredientId) REFERENCES Ingredients(IngredientId) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS CookingSteps (
                StepId INTEGER PRIMARY KEY AUTOINCREMENT,
                RecipeId INTEGER NOT NULL,
                StepNumber INTEGER NOT NULL,
                Instruction TEXT NOT NULL,
                FOREIGN KEY (RecipeId) REFERENCES Recipes(RecipeId) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS MealPlans (
                MealPlanId INTEGER PRIMARY KEY AUTOINCREMENT,
                RecipeId INTEGER NOT NULL,
                PlannedDate TEXT NOT NULL,
                MealType INTEGER NOT NULL,
                PlannedServings INTEGER NOT NULL DEFAULT 4,
                FOREIGN KEY (RecipeId) REFERENCES Recipes(RecipeId) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS ShoppingLists (
                ShoppingListId INTEGER PRIMARY KEY AUTOINCREMENT,
                ListName TEXT NOT NULL,
                CreatedAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS ShoppingListItems (
                ShoppingListItemId INTEGER PRIMARY KEY AUTOINCREMENT,
                ShoppingListId INTEGER NOT NULL,
                IngredientName TEXT NOT NULL,
                Quantity REAL NOT NULL DEFAULT 1,
                Unit TEXT,
                Category INTEGER NOT NULL DEFAULT 6,
                IsPurchased INTEGER NOT NULL DEFAULT 0,
                FOREIGN KEY (ShoppingListId) REFERENCES ShoppingLists(ShoppingListId) ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS IDX_RecipeIngredients_RecipeId ON RecipeIngredients(RecipeId);
            CREATE INDEX IF NOT EXISTS IDX_CookingSteps_RecipeId ON CookingSteps(RecipeId);
            CREATE INDEX IF NOT EXISTS IDX_MealPlans_PlannedDate ON MealPlans(PlannedDate);
            CREATE INDEX IF NOT EXISTS IDX_ShoppingListItems_ListId ON ShoppingListItems(ShoppingListId);
        ";

        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static void SeedInitialData(SqliteConnection connection)
    {
        // Check if recipes already exist
        using var countCmd = connection.CreateCommand();
        countCmd.CommandText = "SELECT COUNT(*) FROM Recipes;";
        var count = Convert.ToInt64(countCmd.ExecuteScalar());

        if (count > 0) return;

        using var transaction = connection.BeginTransaction();

        try
        {
            // Seed Recipes
            InsertRecipe(connection, transaction,
                name: "Vegetable Biryani",
                description: "A fragrant and flavorful Indian rice dish layered with spiced basmati rice, tender mixed vegetables, caramelized onions, and aromatic whole spices.",
                imagePath: "https://images.unsplash.com/photo-1563379091339-03b21ab4a4f8?w=800&auto=format&fit=crop",
                cuisine: "Indian",
                category: "Lunch",
                prepTime: 30,
                cookTime: 40,
                servings: 4,
                difficulty: DifficultyLevel.Medium,
                youtubeUrl: "https://www.youtube.com/watch?v=SgnP_mE5uR0",
                isFavorite: true,
                dietary: "Vegetarian, Vegan, Gluten-Free",
                tips: "Soak basmati rice for 30 minutes before cooking for long, distinct grains. Cook on low heat (dum) to lock in moisture and flavor.",
                ingredients: new[]
                {
                    ("Basmati Rice", 400.0, "g", IngredientCategory.Grains),
                    ("Mixed Vegetables", 300.0, "g", IngredientCategory.Vegetables),
                    ("Onions", 2.0, "pieces", IngredientCategory.Vegetables),
                    ("Tomatoes", 2.0, "pieces", IngredientCategory.Vegetables),
                    ("Ginger-Garlic Paste", 1.0, "tbsp", IngredientCategory.Spices),
                    ("Biryani Masala", 2.0, "tbsp", IngredientCategory.Spices),
                    ("Mint Leaves", 0.5, "cup", IngredientCategory.Vegetables),
                    ("Coriander Leaves", 0.5, "cup", IngredientCategory.Vegetables),
                    ("Cooking Oil or Ghee", 3.0, "tbsp", IngredientCategory.Dairy),
                    ("Whole Spices (Cardamom, Cloves, Bay Leaf)", 1.0, "tbsp", IngredientCategory.Spices),
                    ("Salt", 1.5, "tsp", IngredientCategory.Spices),
                    ("Water", 700.0, "ml", IngredientCategory.Other)
                },
                steps: new[]
                {
                    "Rinse basmati rice thoroughly and soak in water for 30 minutes. Parboil with whole spices and salt until 75% cooked, then drain.",
                    "Heat oil/ghee in a large pan; sauté sliced onions until golden brown, then add ginger-garlic paste and sauté for 1 minute.",
                    "Add chopped tomatoes, mixed vegetables, biryani masala, and salt. Cook for 8 minutes until tender-crisp.",
                    "In a heavy-bottomed pot, spread half the cooked vegetables, layer half the parboiled rice, top with fresh mint, coriander, and fried onions. Repeat layers.",
                    "Cover tightly with foil and lid. Cook on lowest flame (dum) for 20 minutes.",
                    "Turn off heat, let it rest for 5 minutes, gently fluff with a fork, and serve hot with cooling cucumber raita."
                });

            InsertRecipe(connection, transaction,
                name: "Chicken Biryani",
                description: "Royal Mughlai style chicken biryani with succulent marinated chicken pieces layered with saffron-infused basmati rice and roasted spices.",
                imagePath: "https://images.unsplash.com/photo-1633945274405-b6c8069047b0?w=800&auto=format&fit=crop",
                cuisine: "Indian",
                category: "Dinner",
                prepTime: 35,
                cookTime: 45,
                servings: 4,
                difficulty: DifficultyLevel.Medium,
                youtubeUrl: "https://www.youtube.com/watch?v=95BCU1n268w",
                isFavorite: true,
                dietary: "Non-Vegetarian, Gluten-Free",
                tips: "Marinate chicken for at least 1 hour with yogurt and spices for maximum tenderness. Use heavy-gauge cookware for authentic dum cooking.",
                ingredients: new[]
                {
                    ("Chicken Pieces", 600.0, "g", IngredientCategory.Meat),
                    ("Basmati Rice", 400.0, "g", IngredientCategory.Grains),
                    ("Plain Yogurt", 150.0, "g", IngredientCategory.Dairy),
                    ("Onions", 3.0, "pieces", IngredientCategory.Vegetables),
                    ("Ginger-Garlic Paste", 2.0, "tbsp", IngredientCategory.Spices),
                    ("Garam Masala", 1.5, "tsp", IngredientCategory.Spices),
                    ("Turmeric Powder", 0.5, "tsp", IngredientCategory.Spices),
                    ("Red Chili Powder", 1.5, "tsp", IngredientCategory.Spices),
                    ("Saffron Milk", 3.0, "tbsp", IngredientCategory.Dairy),
                    ("Cooking Oil", 4.0, "tbsp", IngredientCategory.Other),
                    ("Fresh Mint", 0.5, "cup", IngredientCategory.Vegetables),
                    ("Salt", 2.0, "tsp", IngredientCategory.Spices)
                },
                steps: new[]
                {
                    "Marinate chicken with yogurt, ginger-garlic paste, red chili powder, turmeric, garam masala, and 1 tsp salt for 1 hour.",
                    "Parboil soaked basmati rice with whole spices until 70% cooked and drain.",
                    "Slice onions thinly and fry in oil until crispy golden brown (birista). Set half aside for garnishing.",
                    "In a heavy pot, sear marinated chicken until lightly browned and half-cooked.",
                    "Layer parboiled rice over chicken, sprinkle fried onions, chopped mint, and warm saffron milk.",
                    "Seal with a tight lid and simmer on low heat for 25 minutes. Rest 10 minutes before serving."
                });

            InsertRecipe(connection, transaction,
                name: "Masala Dosa",
                description: "Golden crispy fermented rice and lentil crepe stuffed with savory spiced potato masala, served with coconut chutney and piping hot sambar.",
                imagePath: "https://images.unsplash.com/photo-1668236543090-82eba5ee5976?w=800&auto=format&fit=crop",
                cuisine: "Indian",
                category: "Breakfast",
                prepTime: 20,
                cookTime: 25,
                servings: 2,
                difficulty: DifficultyLevel.Medium,
                youtubeUrl: "https://www.youtube.com/watch?v=CCab5oh0ZOc",
                isFavorite: true,
                dietary: "Vegetarian, Vegan, Gluten-Free",
                tips: "Ensure the tawa is hot but not smoking. Wipe with a damp cloth between dosas to regulate the surface temperature for even browning.",
                ingredients: new[]
                {
                    ("Dosa Batter", 500.0, "ml", IngredientCategory.Grains),
                    ("Potatoes", 4.0, "pieces", IngredientCategory.Vegetables),
                    ("Onions", 1.0, "pieces", IngredientCategory.Vegetables),
                    ("Mustard Seeds", 1.0, "tsp", IngredientCategory.Spices),
                    ("Curry Leaves", 10.0, "pieces", IngredientCategory.Vegetables),
                    ("Green Chilies", 2.0, "pieces", IngredientCategory.Vegetables),
                    ("Turmeric Powder", 0.5, "tsp", IngredientCategory.Spices),
                    ("Cooking Oil", 3.0, "tbsp", IngredientCategory.Other),
                    ("Fresh Coriander", 2.0, "tbsp", IngredientCategory.Vegetables),
                    ("Salt", 1.0, "tsp", IngredientCategory.Spices)
                },
                steps: new[]
                {
                    "Boil potatoes, peel and roughly mash with a fork.",
                    "Heat 1 tbsp oil in a pan; splutter mustard seeds, curry leaves, and chopped green chilies.",
                    "Add sliced onions, turmeric powder, and salt. Sauté until onions soften.",
                    "Add mashed potatoes and 3 tbsp water; simmer for 3 minutes, then garnish with fresh coriander.",
                    "Heat a flat cast-iron griddle, pour a ladle of dosa batter, and spread thinly in spiral motions.",
                    "Drizzle oil around edges, cook until base is golden brown and crisp, place potato filling in center, roll, and serve."
                });

            InsertRecipe(connection, transaction,
                name: "Idli and Sambar",
                description: "Steamed fluffy, pillowy rice cakes served with a rich, aromatic lentil and vegetable stew loaded with drumsticks, tomatoes, and tamarind.",
                imagePath: "https://images.unsplash.com/photo-1589301760014-d929f3979dbc?w=800&auto=format&fit=crop",
                cuisine: "Indian",
                category: "Breakfast",
                prepTime: 15,
                cookTime: 30,
                servings: 4,
                difficulty: DifficultyLevel.Easy,
                youtubeUrl: "https://www.youtube.com/watch?v=4d8kYm6Y5rI",
                isFavorite: false,
                dietary: "Vegetarian, Vegan, Gluten-Free",
                tips: "Do not over-steam idlis! Exactly 10-12 minutes on medium steam yields cloud-like softness.",
                ingredients: new[]
                {
                    ("Idli Batter", 600.0, "ml", IngredientCategory.Grains),
                    ("Toor Dal (Pigeon Peas)", 150.0, "g", IngredientCategory.Grains),
                    ("Drumstick", 1.0, "pieces", IngredientCategory.Vegetables),
                    ("Carrots", 1.0, "pieces", IngredientCategory.Vegetables),
                    ("Tomatoes", 2.0, "pieces", IngredientCategory.Vegetables),
                    ("Tamarind Pulp", 2.0, "tbsp", IngredientCategory.Other),
                    ("Sambar Powder", 2.0, "tbsp", IngredientCategory.Spices),
                    ("Mustard Seeds", 1.0, "tsp", IngredientCategory.Spices),
                    ("Curry Leaves", 8.0, "pieces", IngredientCategory.Vegetables),
                    ("Asafoetida (Hing)", 1.0, "pinch", IngredientCategory.Spices),
                    ("Salt", 1.5, "tsp", IngredientCategory.Spices),
                    ("Cooking Oil", 2.0, "tbsp", IngredientCategory.Other)
                },
                steps: new[]
                {
                    "Grease idli plates with oil, ladle idli batter, and steam in an idli steamer for 10-12 minutes.",
                    "Pressure cook toor dal with turmeric and water for 4 whistles until soft and mashable.",
                    "In a cooking pot, boil drumstick, carrots, and tomatoes with tamarind water, sambar powder, and salt until cooked.",
                    "Pour mashed dal into vegetable broth, bring to a boil, and adjust consistency with water.",
                    "Temper mustard seeds, curry leaves, and asafoetida in hot oil, pour over sambar.",
                    "Unmold steamed idlis and serve piping hot immersed in fragrant sambar."
                });

            InsertRecipe(connection, transaction,
                name: "Paneer Butter Masala",
                description: "Rich, luscious restaurant-style cottage cheese cubes simmered in a silky tomato, cashew, and butter gravy delicately perfumed with kasuri methi.",
                imagePath: "https://images.unsplash.com/photo-1631452180519-c014fe946bc7?w=800&auto=format&fit=crop",
                cuisine: "Indian",
                category: "Dinner",
                prepTime: 15,
                cookTime: 25,
                servings: 4,
                difficulty: DifficultyLevel.Easy,
                youtubeUrl: "https://www.youtube.com/watch?v=Jm0uJk9QcI8",
                isFavorite: true,
                dietary: "Vegetarian, Gluten-Free",
                tips: "Soak paneer cubes in lukewarm water for 10 minutes prior to cooking for pillow-soft texture.",
                ingredients: new[]
                {
                    ("Paneer (Cottage Cheese)", 300.0, "g", IngredientCategory.Dairy),
                    ("Tomatoes", 4.0, "pieces", IngredientCategory.Vegetables),
                    ("Onions", 1.0, "pieces", IngredientCategory.Vegetables),
                    ("Cashew Nuts", 15.0, "pieces", IngredientCategory.Other),
                    ("Butter", 3.0, "tbsp", IngredientCategory.Dairy),
                    ("Heavy Cream", 3.0, "tbsp", IngredientCategory.Dairy),
                    ("Ginger-Garlic Paste", 1.0, "tbsp", IngredientCategory.Spices),
                    ("Kashmiri Red Chili Powder", 1.0, "tsp", IngredientCategory.Spices),
                    ("Garam Masala", 0.5, "tsp", IngredientCategory.Spices),
                    ("Kasuri Methi (Fenugreek)", 1.0, "tbsp", IngredientCategory.Spices),
                    ("Sugar", 0.5, "tsp", IngredientCategory.Spices),
                    ("Salt", 1.0, "tsp", IngredientCategory.Spices)
                },
                steps: new[]
                {
                    "Boil chopped tomatoes, onions, and cashews in 1 cup water for 10 minutes. Blend until silky smooth and strain.",
                    "Melt 2 tbsp butter in a pan, sauté ginger-garlic paste and Kashmiri chili powder for 30 seconds.",
                    "Pour in the strained tomato-cashew puree and simmer on low heat for 12 minutes until thick.",
                    "Season with salt, sugar, and garam masala.",
                    "Gently slide in paneer cubes and simmer for 3 minutes.",
                    "Stir in fresh cream, remaining butter, and crushed kasuri methi. Serve hot with garlic naan."
                });

            InsertRecipe(connection, transaction,
                name: "Creamy Garlic Alfredo Pasta",
                description: "Silky fettuccine pasta tossed in a luxurious homemade garlic, butter, heavy cream, and freshly grated Parmesan cheese sauce.",
                imagePath: "https://images.unsplash.com/photo-1645112411341-6c4fd023714a?w=800&auto=format&fit=crop",
                cuisine: "Italian",
                category: "Dinner",
                prepTime: 10,
                cookTime: 20,
                servings: 2,
                difficulty: DifficultyLevel.Easy,
                youtubeUrl: "https://www.youtube.com/watch?v=bJUiWdM__Qw",
                isFavorite: false,
                dietary: "Vegetarian",
                tips: "Reserve half a cup of starchy pasta water to help emulsify the sauce into a smooth, glossy coat.",
                ingredients: new[]
                {
                    ("Fettuccine or Penne Pasta", 250.0, "g", IngredientCategory.Grains),
                    ("Butter", 4.0, "tbsp", IngredientCategory.Dairy),
                    ("Garlic Cloves", 4.0, "pieces", IngredientCategory.Vegetables),
                    ("Heavy Whipping Cream", 200.0, "ml", IngredientCategory.Dairy),
                    ("Parmesan Cheese Grated", 80.0, "g", IngredientCategory.Dairy),
                    ("Fresh Parsley", 2.0, "tbsp", IngredientCategory.Vegetables),
                    ("Black Pepper", 0.5, "tsp", IngredientCategory.Spices),
                    ("Salt", 1.0, "tsp", IngredientCategory.Spices)
                },
                steps: new[]
                {
                    "Cook pasta in a pot of heavily salted boiling water until al dente. Reserve 1/2 cup pasta water, then drain.",
                    "Melt butter in a wide pan over medium heat, add minced garlic, and gently sizzle for 1 minute until fragrant.",
                    "Pour in heavy cream and allow it to simmer gently for 3-4 minutes to thicken slightly.",
                    "Turn off heat and whisk in grated Parmesan cheese vigorously until fully melted and velvety.",
                    "Toss in cooked pasta, adding starchy water a spoonful at a time until the sauce clings perfectly.",
                    "Season with cracked black pepper, garnish with freshly chopped parsley, and serve immediately."
                });

            InsertRecipe(connection, transaction,
                name: "Vegetable Fried Rice",
                description: "Classic high-flame wok-tossed jasmine rice with crunchy garden vegetables, garlic, scallions, and savory soy sauce.",
                imagePath: "https://images.unsplash.com/photo-1603133872878-684f208fb84b?w=800&auto=format&fit=crop",
                cuisine: "Asian",
                category: "Lunch",
                prepTime: 15,
                cookTime: 15,
                servings: 3,
                difficulty: DifficultyLevel.Easy,
                youtubeUrl: "https://www.youtube.com/watch?v=ZNy0eE2N3xU",
                isFavorite: false,
                dietary: "Vegetarian, Vegan",
                tips: "Always use cold, day-old refrigerated rice so grains stay separate and get that smoky wok hei flavor.",
                ingredients: new[]
                {
                    ("Cooked Cold Rice", 500.0, "g", IngredientCategory.Grains),
                    ("Carrots Diced", 1.0, "pieces", IngredientCategory.Vegetables),
                    ("French Beans Chopped", 10.0, "pieces", IngredientCategory.Vegetables),
                    ("Bell Pepper Diced", 1.0, "pieces", IngredientCategory.Vegetables),
                    ("Cabbage Shredded", 1.0, "cup", IngredientCategory.Vegetables),
                    ("Spring Onions", 3.0, "pieces", IngredientCategory.Vegetables),
                    ("Garlic Minced", 1.0, "tbsp", IngredientCategory.Spices),
                    ("Soy Sauce", 2.0, "tbsp", IngredientCategory.Spices),
                    ("Vinegar", 1.0, "tsp", IngredientCategory.Other),
                    ("White Pepper", 0.5, "tsp", IngredientCategory.Spices),
                    ("Sesame or Cooking Oil", 2.0, "tbsp", IngredientCategory.Other),
                    ("Salt", 1.0, "tsp", IngredientCategory.Spices)
                },
                steps: new[]
                {
                    "Heat cooking oil in a large wok over high heat until smoking.",
                    "Toss in minced garlic and white parts of spring onions; stir-fry for 30 seconds.",
                    "Add carrots, beans, bell peppers, and cabbage; flash fry for 2 minutes maintaining their crunch.",
                    "Add cold cooked rice, using the spatula to gently separate grains.",
                    "Drizzle soy sauce, vinegar, salt, and white pepper around the sides of the wok.",
                    "Stir-fry vigorously on highest heat for 2-3 minutes, toss in green scallions, and serve hot."
                });

            InsertRecipe(connection, transaction,
                name: "Fluffy Buttermilk Pancakes",
                description: "Golden, pillowy stack of homestyle buttermilk pancakes topped with melting butter and pure maple syrup or fresh berries.",
                imagePath: "https://images.unsplash.com/photo-1528207776546-365bb710ee93?w=800&auto=format&fit=crop",
                cuisine: "American",
                category: "Breakfast",
                prepTime: 10,
                cookTime: 15,
                servings: 4,
                difficulty: DifficultyLevel.Easy,
                youtubeUrl: "https://www.youtube.com/watch?v=GLdl71c33P0",
                isFavorite: true,
                dietary: "Vegetarian",
                tips: "Do not overmix batter. Leaving small lumps ensures soft, tender pancakes instead of dense ones.",
                ingredients: new[]
                {
                    ("All-Purpose Flour", 250.0, "g", IngredientCategory.Grains),
                    ("Sugar", 2.0, "tbsp", IngredientCategory.Spices),
                    ("Baking Powder", 2.0, "tsp", IngredientCategory.Spices),
                    ("Baking Soda", 0.5, "tsp", IngredientCategory.Spices),
                    ("Salt", 0.5, "tsp", IngredientCategory.Spices),
                    ("Buttermilk", 300.0, "ml", IngredientCategory.Dairy),
                    ("Egg", 1.0, "pieces", IngredientCategory.Dairy),
                    ("Melted Butter", 3.0, "tbsp", IngredientCategory.Dairy),
                    ("Vanilla Extract", 1.0, "tsp", IngredientCategory.Spices),
                    ("Maple Syrup", 4.0, "tbsp", IngredientCategory.Other)
                },
                steps: new[]
                {
                    "In a bowl, whisk together flour, sugar, baking powder, baking soda, and salt.",
                    "In a separate bowl, whisk buttermilk, egg, melted butter, and vanilla extract.",
                    "Pour wet ingredients into dry ingredients; stir gently with a spatula until just combined (leave small lumps).",
                    "Heat a non-stick griddle over medium-low heat and lightly butter it.",
                    "Pour 1/4 cup batter for each pancake. Cook until bubbles appear and start bursting (approx 2-3 minutes).",
                    "Flip carefully and cook the other side for 1-2 minutes until golden. Serve immediately with warm maple syrup."
                });

            InsertRecipe(connection, transaction,
                name: "Decadent Chocolate Cake",
                description: "Ultra-moist, rich chocolate fudge cake frosted with silky dark chocolate ganache, perfect for celebrations and sweet cravings.",
                imagePath: "https://images.unsplash.com/photo-1578985545062-69928b1d9587?w=800&auto=format&fit=crop",
                cuisine: "Bakery",
                category: "Desserts",
                prepTime: 20,
                cookTime: 35,
                servings: 8,
                difficulty: DifficultyLevel.Medium,
                youtubeUrl: "https://www.youtube.com/watch?v=qtlhdIfojmc",
                isFavorite: true,
                dietary: "Vegetarian",
                tips: "Hot brewed coffee activates the cocoa powder, releasing deep chocolate notes without tasting like coffee.",
                ingredients: new[]
                {
                    ("All-Purpose Flour", 200.0, "g", IngredientCategory.Grains),
                    ("Cocoa Powder", 60.0, "g", IngredientCategory.Spices),
                    ("Sugar", 250.0, "g", IngredientCategory.Spices),
                    ("Baking Powder", 1.5, "tsp", IngredientCategory.Spices),
                    ("Baking Soda", 1.5, "tsp", IngredientCategory.Spices),
                    ("Milk", 200.0, "ml", IngredientCategory.Dairy),
                    ("Vegetable Oil", 80.0, "ml", IngredientCategory.Other),
                    ("Eggs", 2.0, "pieces", IngredientCategory.Dairy),
                    ("Vanilla Extract", 1.0, "tsp", IngredientCategory.Spices),
                    ("Hot Coffee or Water", 150.0, "ml", IngredientCategory.Other),
                    ("Dark Chocolate", 150.0, "g", IngredientCategory.Other),
                    ("Heavy Cream", 150.0, "ml", IngredientCategory.Dairy)
                },
                steps: new[]
                {
                    "Preheat oven to 175°C (350°F). Grease and dust an 8-inch round cake pan.",
                    "Whisk together flour, cocoa powder, sugar, baking powder, baking soda, and a pinch of salt.",
                    "Add milk, oil, eggs, and vanilla. Beat on medium speed for 2 minutes until smooth.",
                    "Gently whisk in hot coffee/water by hand. Pour thin batter into the prepared pan.",
                    "Bake for 32-35 minutes until a toothpick inserted in center comes out clean. Cool completely.",
                    "Heat cream, pour over chopped dark chocolate, stir until glossy ganache forms, and frost cake lavishly."
                });

            InsertRecipe(connection, transaction,
                name: "Vegetable Sandwich",
                description: "Crispy grilled Bombay-style street sandwich layered with sliced cucumbers, tomatoes, spiced potatoes, beetroot, and spicy mint chutney.",
                imagePath: "https://images.unsplash.com/photo-1528735602780-2552fd46c7af?w=800&auto=format&fit=crop",
                cuisine: "Continental",
                category: "Snacks",
                prepTime: 10,
                cookTime: 10,
                servings: 2,
                difficulty: DifficultyLevel.Easy,
                youtubeUrl: "https://www.youtube.com/watch?v=F01-lJ3jZ3s",
                isFavorite: false,
                dietary: "Vegetarian",
                tips: "Butter the bread thoroughly before spreading mint chutney to keep the slices crisp and prevent sogginess.",
                ingredients: new[]
                {
                    ("Bread Slices", 6.0, "pieces", IngredientCategory.Grains),
                    ("Boiled Potatoes Sliced", 2.0, "pieces", IngredientCategory.Vegetables),
                    ("Cucumber Sliced", 1.0, "pieces", IngredientCategory.Vegetables),
                    ("Tomato Sliced", 1.0, "pieces", IngredientCategory.Vegetables),
                    ("Boiled Beetroot Sliced", 1.0, "pieces", IngredientCategory.Vegetables),
                    ("Mint Coriander Chutney", 3.0, "tbsp", IngredientCategory.Spices),
                    ("Butter", 2.0, "tbsp", IngredientCategory.Dairy),
                    ("Chaat Masala", 1.0, "tsp", IngredientCategory.Spices),
                    ("Grated Cheese", 50.0, "g", IngredientCategory.Dairy)
                },
                steps: new[]
                {
                    "Spread butter evenly across one side of each bread slice, then spread a layer of zesty mint chutney.",
                    "Layer cucumber and tomato slices on the first bread slice, sprinkle with chaat masala.",
                    "Top with second bread slice, layer boiled potato and beetroot slices, sprinkle chaat masala and cheese.",
                    "Cover with third bread slice (buttered side down).",
                    "Grill in a sandwich toaster or on a pan with butter until both sides are golden and crispy.",
                    "Cut into triangles, sprinkle with a pinch of sev or chaat masala, and serve with ketchup."
                });

            // Seed sample Meal Plans for this week
            SeedInitialMealPlans(connection, transaction);

            // Seed default shopping list
            SeedInitialShoppingList(connection, transaction);

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static void InsertRecipe(
        SqliteConnection connection, 
        SqliteTransaction transaction,
        string name, 
        string description, 
        string imagePath, 
        string cuisine, 
        string category, 
        int prepTime, 
        int cookTime, 
        int servings, 
        DifficultyLevel difficulty, 
        string youtubeUrl, 
        bool isFavorite, 
        string dietary, 
        string tips,
        (string Name, double Qty, string Unit, IngredientCategory Cat)[] ingredients,
        string[] steps)
    {
        var insertRecipeSql = @"
            INSERT INTO Recipes (RecipeName, Description, ImagePath, Cuisine, Category, PreparationTime, CookingTime, Servings, Difficulty, YouTubeUrl, IsFavorite, DietaryTags, CookingTips, CreatedAt)
            VALUES (@name, @desc, @img, @cuisine, @cat, @prep, @cook, @serv, @diff, @yt, @fav, @diet, @tips, @created);
            SELECT last_insert_rowid();";

        long recipeId;
        using (var cmd = connection.CreateCommand())
        {
            cmd.Transaction = transaction;
            cmd.CommandText = insertRecipeSql;
            cmd.Parameters.AddWithValue("@name", name);
            cmd.Parameters.AddWithValue("@desc", description);
            cmd.Parameters.AddWithValue("@img", imagePath);
            cmd.Parameters.AddWithValue("@cuisine", cuisine);
            cmd.Parameters.AddWithValue("@cat", category);
            cmd.Parameters.AddWithValue("@prep", prepTime);
            cmd.Parameters.AddWithValue("@cook", cookTime);
            cmd.Parameters.AddWithValue("@serv", servings);
            cmd.Parameters.AddWithValue("@diff", (int)difficulty);
            cmd.Parameters.AddWithValue("@yt", youtubeUrl);
            cmd.Parameters.AddWithValue("@fav", isFavorite ? 1 : 0);
            cmd.Parameters.AddWithValue("@diet", dietary);
            cmd.Parameters.AddWithValue("@tips", tips);
            cmd.Parameters.AddWithValue("@created", DateTime.Now.ToString("o"));
            recipeId = Convert.ToInt64(cmd.ExecuteScalar());
        }

        // Insert ingredients
        foreach (var ing in ingredients)
        {
            long ingredientId;
            var findIngSql = "SELECT IngredientId FROM Ingredients WHERE IngredientName = @name;";
            using (var cmd = connection.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = findIngSql;
                cmd.Parameters.AddWithValue("@name", ing.Name);
                var result = cmd.ExecuteScalar();
                if (result != null)
                {
                    ingredientId = Convert.ToInt64(result);
                }
                else
                {
                    var insertIngSql = @"
                        INSERT INTO Ingredients (IngredientName, DefaultUnit, IngredientCategory)
                        VALUES (@name, @unit, @cat);
                        SELECT last_insert_rowid();";
                    using var insCmd = connection.CreateCommand();
                    insCmd.Transaction = transaction;
                    insCmd.CommandText = insertIngSql;
                    insCmd.Parameters.AddWithValue("@name", ing.Name);
                    insCmd.Parameters.AddWithValue("@unit", ing.Unit);
                    insCmd.Parameters.AddWithValue("@cat", (int)ing.Cat);
                    ingredientId = Convert.ToInt64(insCmd.ExecuteScalar());
                }
            }

            var insertRecipeIngSql = @"
                INSERT INTO RecipeIngredients (RecipeId, IngredientId, Quantity, Unit)
                VALUES (@recId, @ingId, @qty, @unit);";
            using (var cmd = connection.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = insertRecipeIngSql;
                cmd.Parameters.AddWithValue("@recId", recipeId);
                cmd.Parameters.AddWithValue("@ingId", ingredientId);
                cmd.Parameters.AddWithValue("@qty", ing.Qty);
                cmd.Parameters.AddWithValue("@unit", ing.Unit);
                cmd.ExecuteNonQuery();
            }
        }

        // Insert steps
        for (int i = 0; i < steps.Length; i++)
        {
            var insertStepSql = @"
                INSERT INTO CookingSteps (RecipeId, StepNumber, Instruction)
                VALUES (@recId, @stepNum, @instruction);";
            using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = insertStepSql;
            cmd.Parameters.AddWithValue("@recId", recipeId);
            cmd.Parameters.AddWithValue("@stepNum", i + 1);
            cmd.Parameters.AddWithValue("@instruction", steps[i]);
            cmd.ExecuteNonQuery();
        }
    }

    private static void SeedInitialMealPlans(SqliteConnection connection, SqliteTransaction transaction)
    {
        var today = DateTime.Today;

        // Monday to Sunday sample plans matching user prompt example:
        // Monday: Breakfast: Idli and Sambar, Lunch: Vegetable Biryani, Evening Snacks: Vegetable Sandwich, Dinner: Paneer Butter Masala
        // Tuesday: Breakfast: Masala Dosa, Lunch: Vegetable Fried Rice, Evening Snacks: Pancakes, Dinner: Pasta
        var mealPlanEntries = new[]
        {
            (RecipeId: 4, OffsetDays: 0, MealType: MealType.Breakfast),     // Idli & Sambar
            (RecipeId: 1, OffsetDays: 0, MealType: MealType.Lunch),         // Vegetable Biryani
            (RecipeId: 10, OffsetDays: 0, MealType: MealType.EveningSnacks),// Vegetable Sandwich
            (RecipeId: 5, OffsetDays: 0, MealType: MealType.Dinner),        // Paneer Butter Masala

            (RecipeId: 3, OffsetDays: 1, MealType: MealType.Breakfast),     // Masala Dosa
            (RecipeId: 7, OffsetDays: 1, MealType: MealType.Lunch),         // Vegetable Fried Rice
            (RecipeId: 8, OffsetDays: 1, MealType: MealType.EveningSnacks), // Pancakes
            (RecipeId: 6, OffsetDays: 1, MealType: MealType.Dinner)         // Pasta Alfredo
        };

        foreach (var entry in mealPlanEntries)
        {
            var dateStr = today.AddDays(entry.OffsetDays).ToString("yyyy-MM-dd");
            var sql = @"
                INSERT INTO MealPlans (RecipeId, PlannedDate, MealType, PlannedServings)
                VALUES (@recId, @date, @type, 4);";

            using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@recId", entry.RecipeId);
            cmd.Parameters.AddWithValue("@date", dateStr);
            cmd.Parameters.AddWithValue("@type", (int)entry.MealType);
            cmd.ExecuteNonQuery();
        }
    }

    private static void SeedInitialShoppingList(SqliteConnection connection, SqliteTransaction transaction)
    {
        var listSql = @"
            INSERT INTO ShoppingLists (ListName, CreatedAt)
            VALUES ('Weekly Grocery List', @now);
            SELECT last_insert_rowid();";

        long listId;
        using (var cmd = connection.CreateCommand())
        {
            cmd.Transaction = transaction;
            cmd.CommandText = listSql;
            cmd.Parameters.AddWithValue("@now", DateTime.Now.ToString("o"));
            listId = Convert.ToInt64(cmd.ExecuteScalar());
        }

        // Example shopping list matching prompt requirement 8:
        // Rice - 1 kg, Onions - 5 pieces, Tomatoes - 6 pieces, Potatoes - 4 pieces,
        // Cooking oil - 500 ml, Salt - 1 packet, Turmeric powder - 1 small packet, Paneer - 250 g
        var items = new[]
        {
            ("Rice", 1.0, "kg", IngredientCategory.Grains, false),
            ("Onions", 5.0, "pieces", IngredientCategory.Vegetables, false),
            ("Tomatoes", 6.0, "pieces", IngredientCategory.Vegetables, false),
            ("Potatoes", 4.0, "pieces", IngredientCategory.Vegetables, true),
            ("Cooking Oil", 500.0, "ml", IngredientCategory.Other, false),
            ("Salt", 1.0, "packet", IngredientCategory.Spices, true),
            ("Turmeric Powder", 1.0, "packet", IngredientCategory.Spices, false),
            ("Paneer", 250.0, "g", IngredientCategory.Dairy, false)
        };

        foreach (var item in items)
        {
            var itemSql = @"
                INSERT INTO ShoppingListItems (ShoppingListId, IngredientName, Quantity, Unit, Category, IsPurchased)
                VALUES (@listId, @name, @qty, @unit, @cat, @purchased);";
            using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = itemSql;
            cmd.Parameters.AddWithValue("@listId", listId);
            cmd.Parameters.AddWithValue("@name", item.Item1);
            cmd.Parameters.AddWithValue("@qty", item.Item2);
            cmd.Parameters.AddWithValue("@unit", item.Item3);
            cmd.Parameters.AddWithValue("@cat", (int)item.Item4);
            cmd.Parameters.AddWithValue("@purchased", item.Item5 ? 1 : 0);
            cmd.ExecuteNonQuery();
        }
    }
}
