using Microsoft.Data.Sqlite;
using RecipeManager.Data;

namespace RecipeManager.Services;

public interface IDatabaseService
{
    SqliteConnection CreateConnection();
    Task InitializeAsync();
}

public class DatabaseService : IDatabaseService
{
    public SqliteConnection CreateConnection()
    {
        return new SqliteConnection(DatabaseContext.ConnectionString);
    }

    public Task InitializeAsync()
    {
        return Task.Run(() => DatabaseContext.InitializeDatabase());
    }
}
