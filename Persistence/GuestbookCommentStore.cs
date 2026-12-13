using GovenSiteAPI.Models;
using Microsoft.Data.Sqlite;

namespace GovenSiteAPI.Persistence;

public class GuestbookCommentStore(IConfiguration configuration)
{
    private readonly string _connectionString = 
        configuration.GetConnectionString("Guestbook")
        ?? throw new InvalidOperationException(
            "Connection string 'Guestbook' is not configured.");

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS GuestbookComments (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CreatedAt TEXT NOT NULL,
                Name TEXT NOT NULL,
                Comment TEXT NOT NULL
            );
        """;

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task AddAsync(GuestbookCommentRequest request, CancellationToken cancellationToken = default)
    {
        var createdAt = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");

        try
        {
            await using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
            
            await using var transaction = connection.BeginTransaction();
    
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO GuestbookComments (CreatedAt, Name, Comment)
                VALUES ($createdAt, $name, $comment);
            """;
    
            command.Parameters.AddWithValue("$createdAt", createdAt);
            command.Parameters.AddWithValue("$name", request.Name);
            command.Parameters.AddWithValue("$comment", request.Comment);
    
            await command.ExecuteNonQueryAsync(cancellationToken);

            await using var trimCommand = connection.CreateCommand();
            trimCommand.Transaction = transaction;
            trimCommand.CommandText = """
                DELETE FROM GuestbookComments
                WHERE Id NOT IN (
                    SELECT Id
                    FROM GuestbookComments
                    ORDER BY Id DESC
                    LIMIT 30
                );
            """;

            await trimCommand.ExecuteNonQueryAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            throw new Exception("An error occurred while adding the guestbook comment", ex);
        }
    }

    public async Task<List<GuestbookComment>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var comments = new List<GuestbookComment>();
        
        try
        {
            await using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT Id, CreatedAt, Name, Comment
                FROM GuestbookComments
                ORDER BY Id DESC;
            """;


            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var comment = new GuestbookComment
                {
                    Id = reader.GetInt32(0),
                    CreatedAt = reader.GetString(1),
                    Name = reader.GetString(2),
                    Comment = reader.GetString(3)
                };
                comments.Add(comment);
            }
        }
        catch (Exception ex)
        {
            throw new Exception("An error occurred while retrieving guestbook comments", ex);
        }

        return comments;
    }
}
