using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace BookingDesk.Services;

public enum UserRole { Admin, Employee }

public sealed record UserSession(string Username, UserRole Role);

public sealed class AccountStore(string databasePath)
{
    private const int Iterations = 600_000;

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString());
        connection.Open();
        return connection;
    }

    public bool NeedsSetup()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS LocalAccounts (
                Username TEXT PRIMARY KEY COLLATE NOCASE,
                Salt BLOB NOT NULL,
                PasswordHash BLOB NOT NULL,
                Iterations INTEGER NOT NULL
            );
            """;
        command.ExecuteNonQuery();
        command.CommandText = "SELECT COUNT(*) FROM LocalAccounts";
        return (long)command.ExecuteScalar()! == 0;
    }

    public void SetUp(string adminPassword, string employeePassword)
    {
        ValidatePassword(adminPassword);
        ValidatePassword(employeePassword);
        if (adminPassword == employeePassword)
            throw new BookingException("Choose a different password for each account.");

        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT COUNT(*) FROM LocalAccounts";
        if ((long)command.ExecuteScalar()! != 0)
            throw new BookingException("Accounts already exist. Sign in with the passwords set during setup.");

        Insert("admin", adminPassword);
        Insert("employee", employeePassword);
        transaction.Commit();

        void Insert(string username, string password)
        {
            var salt = RandomNumberGenerator.GetBytes(16);
            command.Parameters.Clear();
            command.CommandText = """
                INSERT INTO LocalAccounts (Username, Salt, PasswordHash, Iterations)
                VALUES ($username, $salt, $hash, $iterations)
                """;
            command.Parameters.AddWithValue("$username", username);
            command.Parameters.AddWithValue("$salt", salt);
            command.Parameters.AddWithValue("$hash", Hash(password, salt, Iterations));
            command.Parameters.AddWithValue("$iterations", Iterations);
            command.ExecuteNonQuery();
        }
    }

    public UserSession? SignIn(string username, string password)
    {
        var name = username.Trim().ToLowerInvariant();
        if (name is not ("admin" or "employee") || password.Length is 0 or > 128)
            return null;

        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Salt, PasswordHash, Iterations FROM LocalAccounts WHERE Username = $username";
        command.Parameters.AddWithValue("$username", name);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

        var expected = (byte[])reader[1];
        var actual = Hash(password, (byte[])reader[0], reader.GetInt32(2));
        return CryptographicOperations.FixedTimeEquals(actual, expected)
            ? new UserSession(name, name == "admin" ? UserRole.Admin : UserRole.Employee)
            : null;
    }

    private static byte[] Hash(string password, byte[] salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);

    private static void ValidatePassword(string password)
    {
        if (password.Length is < 12 or > 128 || string.IsNullOrWhiteSpace(password))
            throw new BookingException("Use 12 to 128 characters for each password.");
    }
}
