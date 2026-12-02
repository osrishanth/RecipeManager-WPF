using System.Text;
using Microsoft.Data.Sqlite;
using RecipeManager.Models;

namespace RecipeManager.Services;

public interface IShoppingListService
{
    Task<ShoppingList> GetOrCreateDefaultListAsync();
    Task<List<ShoppingListItem>> GetItemsAsync(int shoppingListId);
    Task<ShoppingListItem> AddItemAsync(int shoppingListId, string name, double quantity, string unit, IngredientCategory category);
    Task<bool> UpdateItemAsync(ShoppingListItem item);
    Task<bool> TogglePurchasedAsync(int itemId, bool isPurchased);
    Task<bool> RemoveItemAsync(int itemId);
    Task<int> ClearPurchasedItemsAsync(int shoppingListId);
    Task<int> GenerateFromRecipeAsync(int shoppingListId, int recipeId, int servings);
    Task<int> GenerateFromDateRangeAsync(int shoppingListId, DateTime startDate, DateTime endDate);
    Task<string> ExportShoppingListTextAsync(int shoppingListId);
}

public class ShoppingListService : IShoppingListService
{
    private readonly IDatabaseService _db;

    public ShoppingListService(IDatabaseService db)
    {
        _db = db;
    }

    public async Task<ShoppingList> GetOrCreateDefaultListAsync()
    {
        return await Task.Run(() =>
        {
            using var connection = _db.CreateConnection();
            connection.Open();

            var findSql = "SELECT ShoppingListId, ListName, CreatedAt FROM ShoppingLists ORDER BY ShoppingListId ASC LIMIT 1;";
            using var findCmd = connection.CreateCommand();
            findCmd.CommandText = findSql;

            using var reader = findCmd.ExecuteReader();
            if (reader.Read())
            {
                return new ShoppingList
                {
                    ShoppingListId = reader.GetInt32(0),
                    ListName = reader.GetString(1),
                    CreatedAt = DateTime.TryParse(reader.GetString(2), out var dt) ? dt : DateTime.Now
                };
            }
            reader.Close();

            // Create default
            var createSql = @"
                INSERT INTO ShoppingLists (ListName, CreatedAt)
                VALUES ('My Shopping List', @now);
                SELECT last_insert_rowid();";
            using var createCmd = connection.CreateCommand();
            createCmd.CommandText = createSql;
            createCmd.Parameters.AddWithValue("@now", DateTime.Now.ToString("o"));
            var newId = Convert.ToInt32(createCmd.ExecuteScalar());

            return new ShoppingList
            {
                ShoppingListId = newId,
                ListName = "My Shopping List",
                CreatedAt = DateTime.Now
            };
        });
    }

    public async Task<List<ShoppingListItem>> GetItemsAsync(int shoppingListId)
    {
        return await Task.Run(() =>
        {
            var items = new List<ShoppingListItem>();
            using var connection = _db.CreateConnection();
            connection.Open();

            var sql = @"
                SELECT ShoppingListItemId, ShoppingListId, IngredientName, Quantity, Unit, Category, IsPurchased
                FROM ShoppingListItems
                WHERE ShoppingListId = @id
                ORDER BY IsPurchased ASC, Category ASC, IngredientName ASC;";

            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@id", shoppingListId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                items.Add(new ShoppingListItem
                {
                    ShoppingListItemId = reader.GetInt32(0),
                    ShoppingListId = reader.GetInt32(1),
                    IngredientName = reader.GetString(2),
                    Quantity = reader.GetDouble(3),
                    Unit = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                    Category = (IngredientCategory)reader.GetInt32(5),
                    IsPurchased = reader.GetInt32(6) == 1
                });
            }

            return items;
        });
    }

    public async Task<ShoppingListItem> AddItemAsync(int shoppingListId, string name, double quantity, string unit, IngredientCategory category)
    {
        return await Task.Run(() =>
        {
            using var connection = _db.CreateConnection();
            connection.Open();

            var sql = @"
                INSERT INTO ShoppingListItems (ShoppingListId, IngredientName, Quantity, Unit, Category, IsPurchased)
                VALUES (@listId, @name, @qty, @unit, @cat, 0);
                SELECT last_insert_rowid();";

            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@listId", shoppingListId);
            cmd.Parameters.AddWithValue("@name", name.Trim());
            cmd.Parameters.AddWithValue("@qty", quantity);
            cmd.Parameters.AddWithValue("@unit", unit?.Trim() ?? string.Empty);
            cmd.Parameters.AddWithValue("@cat", (int)category);

            var id = Convert.ToInt32(cmd.ExecuteScalar());

            return new ShoppingListItem
            {
                ShoppingListItemId = id,
                ShoppingListId = shoppingListId,
                IngredientName = name.Trim(),
                Quantity = quantity,
                Unit = unit?.Trim() ?? string.Empty,
                Category = category,
                IsPurchased = false
            };
        });
    }

    public async Task<bool> UpdateItemAsync(ShoppingListItem item)
    {
        return await Task.Run(() =>
        {
            using var connection = _db.CreateConnection();
            connection.Open();

            var sql = @"
                UPDATE ShoppingListItems
                SET IngredientName = @name, Quantity = @qty, Unit = @unit, Category = @cat, IsPurchased = @pur
                WHERE ShoppingListItemId = @id;";

            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@name", item.IngredientName.Trim());
            cmd.Parameters.AddWithValue("@qty", item.Quantity);
            cmd.Parameters.AddWithValue("@unit", item.Unit?.Trim() ?? string.Empty);
            cmd.Parameters.AddWithValue("@cat", (int)item.Category);
            cmd.Parameters.AddWithValue("@pur", item.IsPurchased ? 1 : 0);
            cmd.Parameters.AddWithValue("@id", item.ShoppingListItemId);

            return cmd.ExecuteNonQuery() > 0;
        });
    }

    public async Task<bool> TogglePurchasedAsync(int itemId, bool isPurchased)
    {
        return await Task.Run(() =>
        {
            using var connection = _db.CreateConnection();
            connection.Open();

            var sql = "UPDATE ShoppingListItems SET IsPurchased = @pur WHERE ShoppingListItemId = @id;";
            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@pur", isPurchased ? 1 : 0);
            cmd.Parameters.AddWithValue("@id", itemId);

            return cmd.ExecuteNonQuery() > 0;
        });
    }

    public async Task<bool> RemoveItemAsync(int itemId)
    {
        return await Task.Run(() =>
        {
            using var connection = _db.CreateConnection();
            connection.Open();

            var sql = "DELETE FROM ShoppingListItems WHERE ShoppingListItemId = @id;";
            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@id", itemId);

            return cmd.ExecuteNonQuery() > 0;
        });
    }

    public async Task<int> ClearPurchasedItemsAsync(int shoppingListId)
    {
        return await Task.Run(() =>
        {
            using var connection = _db.CreateConnection();
            connection.Open();

            var sql = "DELETE FROM ShoppingListItems WHERE ShoppingListId = @id AND IsPurchased = 1;";
            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@id", shoppingListId);

            return cmd.ExecuteNonQuery();
        });
    }

    public async Task<int> GenerateFromRecipeAsync(int shoppingListId, int recipeId, int servings)
    {
        return await Task.Run(() =>
        {
            using var connection = _db.CreateConnection();
            connection.Open();

            // Fetch base servings of recipe
            int baseServings = 4;
            using (var sCmd = connection.CreateCommand())
            {
                sCmd.CommandText = "SELECT Servings FROM Recipes WHERE RecipeId = @recId;";
                sCmd.Parameters.AddWithValue("@recId", recipeId);
                var obj = sCmd.ExecuteScalar();
                if (obj != null) baseServings = Convert.ToInt32(obj);
            }

            if (baseServings <= 0) baseServings = 1;
            if (servings <= 0) servings = baseServings;
            double factor = (double)servings / baseServings;

            // Fetch ingredients
            var itemsToInsert = new List<(string Name, double Quantity, string Unit, IngredientCategory Cat)>();
            var sql = @"
                SELECT i.IngredientName, ri.Quantity, ri.Unit, i.IngredientCategory
                FROM RecipeIngredients ri
                JOIN Ingredients i ON ri.IngredientId = i.IngredientId
                WHERE ri.RecipeId = @recId;";

            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Parameters.AddWithValue("@recId", recipeId);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var name = reader.GetString(0);
                    var rawQty = reader.GetDouble(1);
                    var unit = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
                    var cat = (IngredientCategory)reader.GetInt32(3);
                    var adjustedQty = Math.Round(rawQty * factor, 2);

                    itemsToInsert.Add((name, adjustedQty, unit, cat));
                }
            }

            return MergeAndInsertItems(connection, shoppingListId, itemsToInsert);
        });
    }

    public async Task<int> GenerateFromDateRangeAsync(int shoppingListId, DateTime startDate, DateTime endDate)
    {
        return await Task.Run(() =>
        {
            using var connection = _db.CreateConnection();
            connection.Open();

            var startStr = startDate.ToString("yyyy-MM-dd");
            var endStr = endDate.ToString("yyyy-MM-dd");

            var rawIngredients = new List<(string Name, double Quantity, string Unit, IngredientCategory Cat)>();

            // Query planned meals in range
            var sql = @"
                SELECT mp.PlannedServings, r.Servings, i.IngredientName, ri.Quantity, ri.Unit, i.IngredientCategory
                FROM MealPlans mp
                JOIN Recipes r ON mp.RecipeId = r.RecipeId
                JOIN RecipeIngredients ri ON r.RecipeId = ri.RecipeId
                JOIN Ingredients i ON ri.IngredientId = i.IngredientId
                WHERE mp.PlannedDate >= @start AND mp.PlannedDate <= @end;";

            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Parameters.AddWithValue("@start", startStr);
                cmd.Parameters.AddWithValue("@end", endStr);

                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    int plannedServings = reader.GetInt32(0);
                    int baseServings = reader.GetInt32(1);
                    if (baseServings <= 0) baseServings = 4;
                    if (plannedServings <= 0) plannedServings = baseServings;

                    double factor = (double)plannedServings / baseServings;
                    string ingName = reader.GetString(2);
                    double qty = reader.GetDouble(3) * factor;
                    string unit = reader.IsDBNull(4) ? string.Empty : reader.GetString(4);
                    IngredientCategory cat = (IngredientCategory)reader.GetInt32(5);

                    rawIngredients.Add((ingName, qty, unit, cat));
                }
            }

            return MergeAndInsertItems(connection, shoppingListId, rawIngredients);
        });
    }

    public async Task<string> ExportShoppingListTextAsync(int shoppingListId)
    {
        var items = await GetItemsAsync(shoppingListId);
        var sb = new StringBuilder();

        sb.AppendLine("========================================");
        sb.AppendLine("           RECIPE MANAGER               ");
        sb.AppendLine("            SHOPPING LIST               ");
        sb.AppendLine($" Generated on: {DateTime.Now:yyyy-MM-dd HH:mm}");
        sb.AppendLine("========================================");
        sb.AppendLine();

        var unpurchased = items.Where(i => !i.IsPurchased).GroupBy(i => i.Category).OrderBy(g => g.Key);
        var purchased = items.Where(i => i.IsPurchased).ToList();

        sb.AppendLine("--- ITEMS TO BUY ---");
        int count = 0;
        foreach (var group in unpurchased)
        {
            sb.AppendLine($"\n[{group.Key.ToString().ToUpper()}]");
            foreach (var item in group)
            {
                count++;
                sb.AppendLine($" [ ] {item.IngredientName} - {item.DisplayQuantity}");
            }
        }

        if (count == 0)
        {
            sb.AppendLine("  (All items purchased!)");
        }

        if (purchased.Any())
        {
            sb.AppendLine("\n--- ALREADY PURCHASED ---");
            foreach (var item in purchased)
            {
                sb.AppendLine($" [X] {item.IngredientName} - {item.DisplayQuantity}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("========================================");
        return sb.ToString();
    }

    /// <summary>
    /// Combines compatible units safely (e.g. grams with grams, ml with ml, pieces with pieces).
    /// Prevents incompatible combinations (e.g. grams and ml are never added together).
    /// </summary>
    private static int MergeAndInsertItems(
        SqliteConnection connection, 
        int shoppingListId, 
        List<(string Name, double Quantity, string Unit, IngredientCategory Cat)> rawItems)
    {
        // 1. Group by normalized ingredient name and normalized unit family
        var grouped = new Dictionary<string, (string DisplayName, double TotalBaseQty, string UnitFamily, IngredientCategory Cat)>(StringComparer.OrdinalIgnoreCase);

        foreach (var (name, rawQty, rawUnit, cat) in rawItems)
        {
            if (string.IsNullOrWhiteSpace(name)) continue;

            var (family, baseMultiplier, baseUnit) = AnalyzeUnit(rawUnit);
            var normalizedKey = $"{name.Trim().ToLowerInvariant()}___{family}";

            double baseQty = rawQty * baseMultiplier;

            if (grouped.TryGetValue(normalizedKey, out var existing))
            {
                grouped[normalizedKey] = (existing.DisplayName, existing.TotalBaseQty + baseQty, family, cat);
            }
            else
            {
                grouped[normalizedKey] = (name.Trim(), baseQty, family, cat);
            }
        }

        using var tx = connection.BeginTransaction();
        int addedCount = 0;

        try
        {
            foreach (var entry in grouped.Values)
            {
                var (finalQty, finalUnit) = FormatUnit(entry.TotalBaseQty, entry.UnitFamily);

                // Check if exact item already exists unpurchased in database
                var findSql = @"
                    SELECT ShoppingListItemId, Quantity 
                    FROM ShoppingListItems 
                    WHERE ShoppingListId = @listId AND LOWER(IngredientName) = LOWER(@name) AND LOWER(Unit) = LOWER(@unit) AND IsPurchased = 0
                    LIMIT 1;";

                using var findCmd = connection.CreateCommand();
                findCmd.Transaction = tx;
                findCmd.CommandText = findSql;
                findCmd.Parameters.AddWithValue("@listId", shoppingListId);
                findCmd.Parameters.AddWithValue("@name", entry.DisplayName);
                findCmd.Parameters.AddWithValue("@unit", finalUnit);

                using var reader = findCmd.ExecuteReader();
                if (reader.Read())
                {
                    int existingId = reader.GetInt32(0);
                    double existingQty = reader.GetDouble(1);
                    reader.Close();

                    var updateSql = "UPDATE ShoppingListItems SET Quantity = @qty WHERE ShoppingListItemId = @id;";
                    using var updateCmd = connection.CreateCommand();
                    updateCmd.Transaction = tx;
                    updateCmd.CommandText = updateSql;
                    updateCmd.Parameters.AddWithValue("@qty", Math.Round(existingQty + finalQty, 2));
                    updateCmd.Parameters.AddWithValue("@id", existingId);
                    updateCmd.ExecuteNonQuery();
                    addedCount++;
                }
                else
                {
                    reader.Close();
                    var insertSql = @"
                        INSERT INTO ShoppingListItems (ShoppingListId, IngredientName, Quantity, Unit, Category, IsPurchased)
                        VALUES (@listId, @name, @qty, @unit, @cat, 0);";
                    using var insCmd = connection.CreateCommand();
                    insCmd.Transaction = tx;
                    insCmd.CommandText = insertSql;
                    insCmd.Parameters.AddWithValue("@listId", shoppingListId);
                    insCmd.Parameters.AddWithValue("@name", entry.DisplayName);
                    insCmd.Parameters.AddWithValue("@qty", Math.Round(finalQty, 2));
                    insCmd.Parameters.AddWithValue("@unit", finalUnit);
                    insCmd.Parameters.AddWithValue("@cat", (int)entry.Cat);
                    insCmd.ExecuteNonQuery();
                    addedCount++;
                }
            }

            tx.Commit();
            return addedCount;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private static (string Family, double MultiplierToBase, string BaseUnit) AnalyzeUnit(string? unit)
    {
        var u = (unit ?? string.Empty).Trim().ToLowerInvariant();

        switch (u)
        {
            // Weight family (base: g)
            case "g":
            case "gm":
            case "gms":
            case "gram":
            case "grams":
                return ("weight_g", 1.0, "g");
            case "kg":
            case "kgs":
            case "kilogram":
            case "kilograms":
                return ("weight_g", 1000.0, "g");

            // Volume family (base: ml)
            case "ml":
            case "milliliter":
            case "milliliters":
                return ("volume_ml", 1.0, "ml");
            case "l":
            case "ltr":
            case "liter":
            case "liters":
            case "litre":
            case "litres":
                return ("volume_ml", 1000.0, "ml");

            // Count family
            case "piece":
            case "pieces":
            case "pc":
            case "pcs":
            case "no":
            case "nos":
                return ("count_pcs", 1.0, "pieces");

            // Spoon / Kitchen units
            case "tbsp":
            case "tablespoon":
            case "tablespoons":
                return ("spoon_tbsp", 1.0, "tbsp");
            case "tsp":
            case "teaspoon":
            case "teaspoons":
                return ("spoon_tsp", 1.0, "tsp");
            case "cup":
            case "cups":
                return ("cup", 1.0, "cup");
            case "pinch":
            case "pinches":
                return ("pinch", 1.0, "pinch");
            case "packet":
            case "packets":
            case "pkt":
            case "pkts":
                return ("packet", 1.0, "packet");

            // Unknown / custom unit: isolate by unit text
            default:
                return (string.IsNullOrEmpty(u) ? "none" : $"custom_{u}", 1.0, unit ?? string.Empty);
        }
    }

    private static (double Quantity, string Unit) FormatUnit(double baseQty, string family)
    {
        if (family == "weight_g")
        {
            if (baseQty >= 1000)
            {
                return (Math.Round(baseQty / 1000.0, 2), "kg");
            }
            return (Math.Round(baseQty, 2), "g");
        }

        if (family == "volume_ml")
        {
            if (baseQty >= 1000)
            {
                return (Math.Round(baseQty / 1000.0, 2), "l");
            }
            return (Math.Round(baseQty, 2), "ml");
        }

        if (family == "count_pcs")
        {
            return (Math.Round(baseQty, 0), "pieces");
        }

        if (family == "spoon_tbsp") return (Math.Round(baseQty, 2), "tbsp");
        if (family == "spoon_tsp") return (Math.Round(baseQty, 2), "tsp");
        if (family == "cup") return (Math.Round(baseQty, 2), "cup");
        if (family == "pinch") return (Math.Round(baseQty, 1), "pinch");
        if (family == "packet") return (Math.Round(baseQty, 1), "packet");

        if (family.StartsWith("custom_"))
        {
            return (Math.Round(baseQty, 2), family.Substring("custom_".Length));
        }

        return (Math.Round(baseQty, 2), string.Empty);
    }
}
