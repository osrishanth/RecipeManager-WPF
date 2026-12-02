using System.Collections.ObjectModel;
using Microsoft.Data.Sqlite;
using RecipeManager.Models;

namespace RecipeManager.Services;

public interface IRecipeService
{
    Task<List<Recipe>> GetRecipesAsync(
        string? searchQuery = null,
        string? category = null,
        string? cuisine = null,
        DifficultyLevel? difficulty = null,
        int? maxCookingTime = null,
        string? dietaryPreference = null,
        string? sortBy = null);

    Task<Recipe?> GetRecipeByIdAsync(int recipeId);
    Task<int> SaveRecipeAsync(Recipe recipe);
    Task<bool> DeleteRecipeAsync(int recipeId);
    Task<bool> ToggleFavoriteAsync(int recipeId);
    Task<List<Recipe>> GetFeaturedRecipesAsync(int count = 4);
    Task<List<Recipe>> GetRecentRecipesAsync(int count = 6);
    Task<List<Recipe>> GetFavoriteRecipesAsync();
    Task<List<string>> GetAllCuisinesAsync();
    Task<List<string>> GetAllCategoriesAsync();
    Task<Recipe> GenerateAndSaveRecipeAsync(string foodName);
}

public class RecipeService : IRecipeService
{
    private readonly IDatabaseService _db;
    private readonly IAiRecipeGeneratorService _aiGenerator;

    public RecipeService(IDatabaseService db, IAiRecipeGeneratorService? aiGenerator = null)
    {
        _db = db;
        _aiGenerator = aiGenerator ?? new AiRecipeGeneratorService();
    }

    public async Task<Recipe> GenerateAndSaveRecipeAsync(string foodName)
    {
        var recipe = await _aiGenerator.GenerateRecipeAsync(foodName);
        int id = await SaveRecipeAsync(recipe);
        recipe.RecipeId = id;
        return recipe;
    }

    public async Task<List<Recipe>> GetRecipesAsync(
        string? searchQuery = null,
        string? category = null,
        string? cuisine = null,
        DifficultyLevel? difficulty = null,
        int? maxCookingTime = null,
        string? dietaryPreference = null,
        string? sortBy = null)
    {
        return await Task.Run(() =>
        {
            var recipes = new List<Recipe>();
            using var connection = _db.CreateConnection();
            connection.Open();

            var query = "SELECT RecipeId, RecipeName, Description, ImagePath, Cuisine, Category, PreparationTime, CookingTime, Servings, Difficulty, YouTubeUrl, IsFavorite, DietaryTags, CookingTips, CreatedAt FROM Recipes WHERE 1=1";
            using var cmd = connection.CreateCommand();

            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                query += " AND (RecipeName LIKE @search OR Description LIKE @search OR Cuisine LIKE @search OR DietaryTags LIKE @search)";
                cmd.Parameters.AddWithValue("@search", $"%{searchQuery.Trim()}%");
            }

            if (!string.IsNullOrWhiteSpace(category) && category != "All")
            {
                if (category == "Vegetarian")
                {
                    query += " AND DietaryTags LIKE '%Vegetarian%' AND DietaryTags NOT LIKE '%Non-Vegetarian%'";
                }
                else if (category == "Non-Vegetarian")
                {
                    query += " AND DietaryTags LIKE '%Non-Vegetarian%'";
                }
                else
                {
                    query += " AND Category = @category";
                    cmd.Parameters.AddWithValue("@category", category);
                }
            }

            if (!string.IsNullOrWhiteSpace(cuisine) && cuisine != "All Cuisines")
            {
                query += " AND Cuisine = @cuisine";
                cmd.Parameters.AddWithValue("@cuisine", cuisine);
            }

            if (difficulty.HasValue)
            {
                query += " AND Difficulty = @difficulty";
                cmd.Parameters.AddWithValue("@difficulty", (int)difficulty.Value);
            }

            if (maxCookingTime.HasValue && maxCookingTime.Value > 0)
            {
                query += " AND (PreparationTime + CookingTime) <= @maxTime";
                cmd.Parameters.AddWithValue("@maxTime", maxCookingTime.Value);
            }

            if (!string.IsNullOrWhiteSpace(dietaryPreference) && dietaryPreference != "All")
            {
                query += " AND DietaryTags LIKE @dietary";
                cmd.Parameters.AddWithValue("@dietary", $"%{dietaryPreference}%");
            }

            // Sorting
            query += sortBy switch
            {
                "Time (Quickest)" => " ORDER BY (PreparationTime + CookingTime) ASC",
                "Time (Longest)" => " ORDER BY (PreparationTime + CookingTime) DESC",
                "Servings" => " ORDER BY Servings DESC",
                "Name (Z-A)" => " ORDER BY RecipeName DESC",
                "Recently Added" => " ORDER BY RecipeId DESC",
                _ => " ORDER BY RecipeName ASC"
            };

            cmd.CommandText = query;

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                recipes.Add(MapRecipe(reader));
            }

            return recipes;
        });
    }

    public async Task<Recipe?> GetRecipeByIdAsync(int recipeId)
    {
        return await Task.Run(() =>
        {
            using var connection = _db.CreateConnection();
            connection.Open();

            var query = "SELECT RecipeId, RecipeName, Description, ImagePath, Cuisine, Category, PreparationTime, CookingTime, Servings, Difficulty, YouTubeUrl, IsFavorite, DietaryTags, CookingTips, CreatedAt FROM Recipes WHERE RecipeId = @id;";
            using var cmd = connection.CreateCommand();
            cmd.CommandText = query;
            cmd.Parameters.AddWithValue("@id", recipeId);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;

            var recipe = MapRecipe(reader);
            reader.Close();

            // Load Ingredients
            var ingSql = @"
                SELECT ri.RecipeIngredientId, ri.RecipeId, ri.IngredientId, ri.Quantity, ri.Unit, i.IngredientName, i.IngredientCategory
                FROM RecipeIngredients ri
                JOIN Ingredients i ON ri.IngredientId = i.IngredientId
                WHERE ri.RecipeId = @id
                ORDER BY ri.RecipeIngredientId ASC;";
            using var ingCmd = connection.CreateCommand();
            ingCmd.CommandText = ingSql;
            ingCmd.Parameters.AddWithValue("@id", recipeId);

            using var ingReader = ingCmd.ExecuteReader();
            while (ingReader.Read())
            {
                recipe.Ingredients.Add(new RecipeIngredient
                {
                    RecipeIngredientId = ingReader.GetInt32(0),
                    RecipeId = ingReader.GetInt32(1),
                    IngredientId = ingReader.GetInt32(2),
                    Quantity = ingReader.GetDouble(3),
                    Unit = ingReader.IsDBNull(4) ? string.Empty : ingReader.GetString(4),
                    IngredientName = ingReader.GetString(5),
                    Category = (IngredientCategory)ingReader.GetInt32(6)
                });
            }
            ingReader.Close();

            // Load Cooking Steps
            var stepSql = @"
                SELECT StepId, RecipeId, StepNumber, Instruction
                FROM CookingSteps
                WHERE RecipeId = @id
                ORDER BY StepNumber ASC;";
            using var stepCmd = connection.CreateCommand();
            stepCmd.CommandText = stepSql;
            stepCmd.Parameters.AddWithValue("@id", recipeId);

            using var stepReader = stepCmd.ExecuteReader();
            while (stepReader.Read())
            {
                recipe.CookingSteps.Add(new CookingStep
                {
                    StepId = stepReader.GetInt32(0),
                    RecipeId = stepReader.GetInt32(1),
                    StepNumber = stepReader.GetInt32(2),
                    Instruction = stepReader.GetString(3)
                });
            }

            return recipe;
        });
    }

    public async Task<int> SaveRecipeAsync(Recipe recipe)
    {
        return await Task.Run(() =>
        {
            using var connection = _db.CreateConnection();
            connection.Open();
            using var tx = connection.BeginTransaction();

            try
            {
                int recipeId = recipe.RecipeId;

                if (recipeId <= 0)
                {
                    // Insert
                    var insertSql = @"
                        INSERT INTO Recipes (RecipeName, Description, ImagePath, Cuisine, Category, PreparationTime, CookingTime, Servings, Difficulty, YouTubeUrl, IsFavorite, DietaryTags, CookingTips, CreatedAt)
                        VALUES (@name, @desc, @img, @cuisine, @cat, @prep, @cook, @serv, @diff, @yt, @fav, @diet, @tips, @created);
                        SELECT last_insert_rowid();";
                    using var cmd = connection.CreateCommand();
                    cmd.Transaction = tx;
                    cmd.CommandText = insertSql;
                    cmd.Parameters.AddWithValue("@name", recipe.RecipeName);
                    cmd.Parameters.AddWithValue("@desc", recipe.Description ?? string.Empty);
                    cmd.Parameters.AddWithValue("@img", recipe.ImagePath ?? string.Empty);
                    cmd.Parameters.AddWithValue("@cuisine", recipe.Cuisine ?? "Indian");
                    cmd.Parameters.AddWithValue("@cat", recipe.Category ?? "Dinner");
                    cmd.Parameters.AddWithValue("@prep", recipe.PreparationTime);
                    cmd.Parameters.AddWithValue("@cook", recipe.CookingTime);
                    cmd.Parameters.AddWithValue("@serv", recipe.Servings);
                    cmd.Parameters.AddWithValue("@diff", (int)recipe.Difficulty);
                    cmd.Parameters.AddWithValue("@yt", recipe.YouTubeUrl ?? string.Empty);
                    cmd.Parameters.AddWithValue("@fav", recipe.IsFavorite ? 1 : 0);
                    cmd.Parameters.AddWithValue("@diet", recipe.DietaryTags ?? string.Empty);
                    cmd.Parameters.AddWithValue("@tips", recipe.CookingTips ?? string.Empty);
                    cmd.Parameters.AddWithValue("@created", DateTime.Now.ToString("o"));

                    recipeId = Convert.ToInt32(cmd.ExecuteScalar());
                    recipe.RecipeId = recipeId;
                }
                else
                {
                    // Update
                    var updateSql = @"
                        UPDATE Recipes
                        SET RecipeName = @name, Description = @desc, ImagePath = @img, Cuisine = @cuisine,
                            Category = @cat, PreparationTime = @prep, CookingTime = @cook, Servings = @serv,
                            Difficulty = @diff, YouTubeUrl = @yt, IsFavorite = @fav, DietaryTags = @diet,
                            CookingTips = @tips
                        WHERE RecipeId = @id;";
                    using var cmd = connection.CreateCommand();
                    cmd.Transaction = tx;
                    cmd.CommandText = updateSql;
                    cmd.Parameters.AddWithValue("@name", recipe.RecipeName);
                    cmd.Parameters.AddWithValue("@desc", recipe.Description ?? string.Empty);
                    cmd.Parameters.AddWithValue("@img", recipe.ImagePath ?? string.Empty);
                    cmd.Parameters.AddWithValue("@cuisine", recipe.Cuisine ?? "Indian");
                    cmd.Parameters.AddWithValue("@cat", recipe.Category ?? "Dinner");
                    cmd.Parameters.AddWithValue("@prep", recipe.PreparationTime);
                    cmd.Parameters.AddWithValue("@cook", recipe.CookingTime);
                    cmd.Parameters.AddWithValue("@serv", recipe.Servings);
                    cmd.Parameters.AddWithValue("@diff", (int)recipe.Difficulty);
                    cmd.Parameters.AddWithValue("@yt", recipe.YouTubeUrl ?? string.Empty);
                    cmd.Parameters.AddWithValue("@fav", recipe.IsFavorite ? 1 : 0);
                    cmd.Parameters.AddWithValue("@diet", recipe.DietaryTags ?? string.Empty);
                    cmd.Parameters.AddWithValue("@tips", recipe.CookingTips ?? string.Empty);
                    cmd.Parameters.AddWithValue("@id", recipeId);
                    cmd.ExecuteNonQuery();

                    // Delete existing recipe ingredients and steps to re-insert cleanly
                    using var delIngCmd = connection.CreateCommand();
                    delIngCmd.Transaction = tx;
                    delIngCmd.CommandText = "DELETE FROM RecipeIngredients WHERE RecipeId = @id;";
                    delIngCmd.Parameters.AddWithValue("@id", recipeId);
                    delIngCmd.ExecuteNonQuery();

                    using var delStepCmd = connection.CreateCommand();
                    delStepCmd.Transaction = tx;
                    delStepCmd.CommandText = "DELETE FROM CookingSteps WHERE RecipeId = @id;";
                    delStepCmd.Parameters.AddWithValue("@id", recipeId);
                    delStepCmd.ExecuteNonQuery();
                }

                // Insert Ingredients
                foreach (var ing in recipe.Ingredients)
                {
                    if (string.IsNullOrWhiteSpace(ing.IngredientName)) continue;

                    int ingredientId = 0;
                    using (var findCmd = connection.CreateCommand())
                    {
                        findCmd.Transaction = tx;
                        findCmd.CommandText = "SELECT IngredientId FROM Ingredients WHERE IngredientName = @name;";
                        findCmd.Parameters.AddWithValue("@name", ing.IngredientName.Trim());
                        var obj = findCmd.ExecuteScalar();
                        if (obj != null) ingredientId = Convert.ToInt32(obj);
                    }

                    if (ingredientId == 0)
                    {
                        using var insertIngCmd = connection.CreateCommand();
                        insertIngCmd.Transaction = tx;
                        insertIngCmd.CommandText = @"
                            INSERT INTO Ingredients (IngredientName, DefaultUnit, IngredientCategory)
                            VALUES (@name, @unit, @cat);
                            SELECT last_insert_rowid();";
                        insertIngCmd.Parameters.AddWithValue("@name", ing.IngredientName.Trim());
                        insertIngCmd.Parameters.AddWithValue("@unit", ing.Unit ?? string.Empty);
                        insertIngCmd.Parameters.AddWithValue("@cat", (int)ing.Category);
                        ingredientId = Convert.ToInt32(insertIngCmd.ExecuteScalar());
                    }

                    using (var insRecipeIngCmd = connection.CreateCommand())
                    {
                        insRecipeIngCmd.Transaction = tx;
                        insRecipeIngCmd.CommandText = @"
                            INSERT INTO RecipeIngredients (RecipeId, IngredientId, Quantity, Unit)
                            VALUES (@recId, @ingId, @qty, @unit);";
                        insRecipeIngCmd.Parameters.AddWithValue("@recId", recipeId);
                        insRecipeIngCmd.Parameters.AddWithValue("@ingId", ingredientId);
                        insRecipeIngCmd.Parameters.AddWithValue("@qty", ing.Quantity);
                        insRecipeIngCmd.Parameters.AddWithValue("@unit", ing.Unit ?? string.Empty);
                        insRecipeIngCmd.ExecuteNonQuery();
                    }
                }

                // Insert Cooking Steps
                int stepNum = 1;
                foreach (var step in recipe.CookingSteps)
                {
                    if (string.IsNullOrWhiteSpace(step.Instruction)) continue;

                    using var insStepCmd = connection.CreateCommand();
                    insStepCmd.Transaction = tx;
                    insStepCmd.CommandText = @"
                        INSERT INTO CookingSteps (RecipeId, StepNumber, Instruction)
                        VALUES (@recId, @stepNum, @instruction);";
                    insStepCmd.Parameters.AddWithValue("@recId", recipeId);
                    insStepCmd.Parameters.AddWithValue("@stepNum", stepNum++);
                    insStepCmd.Parameters.AddWithValue("@instruction", step.Instruction.Trim());
                    insStepCmd.ExecuteNonQuery();
                }

                tx.Commit();
                return recipeId;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        });
    }

    public async Task<bool> DeleteRecipeAsync(int recipeId)
    {
        return await Task.Run(() =>
        {
            using var connection = _db.CreateConnection();
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM Recipes WHERE RecipeId = @id;";
            cmd.Parameters.AddWithValue("@id", recipeId);
            return cmd.ExecuteNonQuery() > 0;
        });
    }

    public async Task<bool> ToggleFavoriteAsync(int recipeId)
    {
        return await Task.Run(() =>
        {
            using var connection = _db.CreateConnection();
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "UPDATE Recipes SET IsFavorite = CASE WHEN IsFavorite = 1 THEN 0 ELSE 1 END WHERE RecipeId = @id;";
            cmd.Parameters.AddWithValue("@id", recipeId);
            return cmd.ExecuteNonQuery() > 0;
        });
    }

    public async Task<List<Recipe>> GetFeaturedRecipesAsync(int count = 4)
    {
        return await Task.Run(() =>
        {
            var recipes = new List<Recipe>();
            using var connection = _db.CreateConnection();
            connection.Open();

            var query = $"SELECT RecipeId, RecipeName, Description, ImagePath, Cuisine, Category, PreparationTime, CookingTime, Servings, Difficulty, YouTubeUrl, IsFavorite, DietaryTags, CookingTips, CreatedAt FROM Recipes WHERE IsFavorite = 1 ORDER BY RecipeId ASC LIMIT {count};";
            using var cmd = connection.CreateCommand();
            cmd.CommandText = query;

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                recipes.Add(MapRecipe(reader));
            }

            // Fallback if not enough favorites
            if (recipes.Count < count)
            {
                reader.Close();
                var fallbackCmd = connection.CreateCommand();
                fallbackCmd.CommandText = $"SELECT RecipeId, RecipeName, Description, ImagePath, Cuisine, Category, PreparationTime, CookingTime, Servings, Difficulty, YouTubeUrl, IsFavorite, DietaryTags, CookingTips, CreatedAt FROM Recipes ORDER BY RecipeId ASC LIMIT {count};";
                using var fbReader = fallbackCmd.ExecuteReader();
                recipes.Clear();
                while (fbReader.Read())
                {
                    recipes.Add(MapRecipe(fbReader));
                }
            }

            return recipes;
        });
    }

    public async Task<List<Recipe>> GetRecentRecipesAsync(int count = 6)
    {
        return await Task.Run(() =>
        {
            var recipes = new List<Recipe>();
            using var connection = _db.CreateConnection();
            connection.Open();

            var query = $"SELECT RecipeId, RecipeName, Description, ImagePath, Cuisine, Category, PreparationTime, CookingTime, Servings, Difficulty, YouTubeUrl, IsFavorite, DietaryTags, CookingTips, CreatedAt FROM Recipes ORDER BY RecipeId DESC LIMIT {count};";
            using var cmd = connection.CreateCommand();
            cmd.CommandText = query;

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                recipes.Add(MapRecipe(reader));
            }

            return recipes;
        });
    }

    public async Task<List<Recipe>> GetFavoriteRecipesAsync()
    {
        return await Task.Run(() =>
        {
            var recipes = new List<Recipe>();
            using var connection = _db.CreateConnection();
            connection.Open();

            var query = "SELECT RecipeId, RecipeName, Description, ImagePath, Cuisine, Category, PreparationTime, CookingTime, Servings, Difficulty, YouTubeUrl, IsFavorite, DietaryTags, CookingTips, CreatedAt FROM Recipes WHERE IsFavorite = 1 ORDER BY RecipeName ASC;";
            using var cmd = connection.CreateCommand();
            cmd.CommandText = query;

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                recipes.Add(MapRecipe(reader));
            }

            return recipes;
        });
    }

    public async Task<List<string>> GetAllCuisinesAsync()
    {
        return await Task.Run(() =>
        {
            var list = new List<string> { "All Cuisines" };
            using var connection = _db.CreateConnection();
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT DISTINCT Cuisine FROM Recipes WHERE Cuisine IS NOT NULL AND Cuisine != '' ORDER BY Cuisine ASC;";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(reader.GetString(0));
            }
            return list;
        });
    }

    public async Task<List<string>> GetAllCategoriesAsync()
    {
        return await Task.Run(() =>
        {
            var list = new List<string> { "All", "Breakfast", "Lunch", "Dinner", "Snacks", "Desserts", "Vegetarian", "Non-Vegetarian" };
            return list;
        });
    }

    private static Recipe MapRecipe(SqliteDataReader reader)
    {
        return new Recipe
        {
            RecipeId = reader.GetInt32(0),
            RecipeName = reader.GetString(1),
            Description = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
            ImagePath = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
            Cuisine = reader.IsDBNull(4) ? "Indian" : reader.GetString(4),
            Category = reader.IsDBNull(5) ? "Dinner" : reader.GetString(5),
            PreparationTime = reader.GetInt32(6),
            CookingTime = reader.GetInt32(7),
            Servings = reader.GetInt32(8),
            Difficulty = (DifficultyLevel)reader.GetInt32(9),
            YouTubeUrl = reader.IsDBNull(10) ? string.Empty : reader.GetString(10),
            IsFavorite = reader.GetInt32(11) == 1,
            DietaryTags = reader.IsDBNull(12) ? string.Empty : reader.GetString(12),
            CookingTips = reader.IsDBNull(13) ? string.Empty : reader.GetString(13),
            CreatedAt = DateTime.TryParse(reader.GetString(14), out var dt) ? dt : DateTime.Now
        };
    }
}
