using Microsoft.Extensions.Configuration;
using MySql.Data.MySqlClient;
using System;

internal static class SQLService
{
    public static string ConnectionString;
    public static void Initialtion(IConfigurationRoot configuration) 
    {
        MySQLObject.RegisterSubclass<Users>("users",()=> new Users() );
        ConnectionString = configuration.GetConnectionString("DefaultConnection");
        ConnectionDB();
    }
    private static void ConnectionDB()
    {
        try
        {
            using var connection = new MySqlConnection(ConnectionString);
            connection.Open();

            using var command = new MySqlCommand("SELECT VERSION()", connection);
            var version = command.ExecuteScalar();
            Console.WriteLine($"Connected to: {version}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Connection failed: {ex.Message}");
        }
    }
}
