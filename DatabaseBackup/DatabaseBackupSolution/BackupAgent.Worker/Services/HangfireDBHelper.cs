using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BackupAgent.Worker.Services
{
    //internal static class HangfireDBHelper
    //{
    //    static async Task EnsureHangfireDatabaseExistsAsync(string connectionString)
    //    {
    //        var connectionStringBuilder =
    //            new SqlConnectionStringBuilder(connectionString);

    //        string databaseName = connectionStringBuilder.InitialCatalog;

    //        if (string.IsNullOrWhiteSpace(databaseName))
    //        {
    //            throw new InvalidOperationException(
    //                "The Hangfire connection string must specify a database name.");
    //        }

    //        connectionStringBuilder.InitialCatalog = "master";

    //        await using var connection =
    //            new SqlConnection(connectionStringBuilder.ConnectionString);

    //        await connection.OpenAsync();

    //        const string sql = @"
    //            IF DB_ID(@databaseName) IS NULL
    //            BEGIN
    //                DECLARE @sql NVARCHAR(MAX);
    //                SET @sql = N'CREATE DATABASE ' + QUOTENAME(@databaseName);
    //                EXEC(@sql);
    //            END";

    //        await using var command = new SqlCommand(sql, connection);

    //        command.Parameters.AddWithValue("@databaseName", databaseName);

    //        await command.ExecuteNonQueryAsync();

    //        Console.WriteLine(
    //            $"Development check: Hangfire database '{databaseName}' is ready.");
    //    }
    //}
}
