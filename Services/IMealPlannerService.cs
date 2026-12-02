using Microsoft.Data.Sqlite;
using RecipeManager.Models;

namespace RecipeManager.Services;

public interface IMealPlannerService
{
    Task<List<MealPlan>> GetMealPlansForDateAsync(DateTime date);
    Task<List<MealPlan>> GetMealPlansForWeekAsync(DateTime startOfWeek);
    Task<List<MealPlan>> GetTodayMealPlansAsync();
    Task<bool> AddMealPlanAsync(MealPlan plan);
    Task<bool> RemoveMealPlanAsync(int mealPlanId);
    Task<bool> UpdateMealPlanAsync(MealPlan plan);
}

public class MealPlannerService : IMealPlannerService
{
    private readonly IDatabaseService _db;

    public MealPlannerService(IDatabaseService db)
    {
        _db = db;
    }

    public async Task<List<MealPlan>> GetMealPlansForDateAsync(DateTime date)
    {
        return await Task.Run(() =>
        {
            var plans = new List<MealPlan>();
            var dateStr = date.ToString("yyyy-MM-dd");

            using var connection = _db.CreateConnection();
            connection.Open();

            var sql = @"
                SELECT mp.MealPlanId, mp.RecipeId, mp.PlannedDate, mp.MealType, mp.PlannedServings,
                       r.RecipeName, r.ImagePath, r.PreparationTime, r.CookingTime, r.Cuisine, r.Category, r.YouTubeUrl
                FROM MealPlans mp
                JOIN Recipes r ON mp.RecipeId = r.RecipeId
                WHERE mp.PlannedDate = @date
                ORDER BY mp.MealType ASC;";

            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@date", dateStr);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                plans.Add(MapMealPlan(reader));
            }

            return plans;
        });
    }

    public async Task<List<MealPlan>> GetMealPlansForWeekAsync(DateTime startOfWeek)
    {
        return await Task.Run(() =>
        {
            var plans = new List<MealPlan>();
            var startDateStr = startOfWeek.ToString("yyyy-MM-dd");
            var endDateStr = startOfWeek.AddDays(6).ToString("yyyy-MM-dd");

            using var connection = _db.CreateConnection();
            connection.Open();

            var sql = @"
                SELECT mp.MealPlanId, mp.RecipeId, mp.PlannedDate, mp.MealType, mp.PlannedServings,
                       r.RecipeName, r.ImagePath, r.PreparationTime, r.CookingTime, r.Cuisine, r.Category, r.YouTubeUrl
                FROM MealPlans mp
                JOIN Recipes r ON mp.RecipeId = r.RecipeId
                WHERE mp.PlannedDate >= @start AND mp.PlannedDate <= @end
                ORDER BY mp.PlannedDate ASC, mp.MealType ASC;";

            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@start", startDateStr);
            cmd.Parameters.AddWithValue("@end", endDateStr);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                plans.Add(MapMealPlan(reader));
            }

            return plans;
        });
    }

    public async Task<List<MealPlan>> GetTodayMealPlansAsync()
    {
        return await GetMealPlansForDateAsync(DateTime.Today);
    }

    public async Task<bool> AddMealPlanAsync(MealPlan plan)
    {
        return await Task.Run(() =>
        {
            using var connection = _db.CreateConnection();
            connection.Open();

            var sql = @"
                INSERT INTO MealPlans (RecipeId, PlannedDate, MealType, PlannedServings)
                VALUES (@recId, @date, @type, @serv);
                SELECT last_insert_rowid();";

            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@recId", plan.RecipeId);
            cmd.Parameters.AddWithValue("@date", plan.PlannedDate.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("@type", (int)plan.MealType);
            cmd.Parameters.AddWithValue("@serv", plan.PlannedServings > 0 ? plan.PlannedServings : 4);

            var id = cmd.ExecuteScalar();
            if (id != null)
            {
                plan.MealPlanId = Convert.ToInt32(id);
                return true;
            }
            return false;
        });
    }

    public async Task<bool> RemoveMealPlanAsync(int mealPlanId)
    {
        return await Task.Run(() =>
        {
            using var connection = _db.CreateConnection();
            connection.Open();

            using var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM MealPlans WHERE MealPlanId = @id;";
            cmd.Parameters.AddWithValue("@id", mealPlanId);

            return cmd.ExecuteNonQuery() > 0;
        });
    }

    public async Task<bool> UpdateMealPlanAsync(MealPlan plan)
    {
        return await Task.Run(() =>
        {
            using var connection = _db.CreateConnection();
            connection.Open();

            var sql = @"
                UPDATE MealPlans
                SET RecipeId = @recId, PlannedDate = @date, MealType = @type, PlannedServings = @serv
                WHERE MealPlanId = @id;";

            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@recId", plan.RecipeId);
            cmd.Parameters.AddWithValue("@date", plan.PlannedDate.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("@type", (int)plan.MealType);
            cmd.Parameters.AddWithValue("@serv", plan.PlannedServings);
            cmd.Parameters.AddWithValue("@id", plan.MealPlanId);

            return cmd.ExecuteNonQuery() > 0;
        });
    }

    private static MealPlan MapMealPlan(SqliteDataReader reader)
    {
        var plan = new MealPlan
        {
            MealPlanId = reader.GetInt32(0),
            RecipeId = reader.GetInt32(1),
            PlannedDate = DateTime.TryParse(reader.GetString(2), out var d) ? d : DateTime.Today,
            MealType = (MealType)reader.GetInt32(3),
            PlannedServings = reader.GetInt32(4)
        };

        plan.Recipe = new Recipe
        {
            RecipeId = plan.RecipeId,
            RecipeName = reader.GetString(5),
            ImagePath = reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
            PreparationTime = reader.GetInt32(7),
            CookingTime = reader.GetInt32(8),
            Cuisine = reader.IsDBNull(9) ? string.Empty : reader.GetString(9),
            Category = reader.IsDBNull(10) ? string.Empty : reader.GetString(10),
            YouTubeUrl = reader.IsDBNull(11) ? string.Empty : reader.GetString(11)
        };

        return plan;
    }
}
