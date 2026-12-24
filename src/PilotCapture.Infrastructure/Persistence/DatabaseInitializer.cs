using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PilotCapture.Domain;

namespace PilotCapture.Infrastructure.Persistence;

public sealed class DatabaseInitializer(PilotCaptureDbContext dbContext)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var connection = dbContext.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        await using (var pragma = connection.CreateCommand())
        {
            pragma.CommandText = "PRAGMA journal_mode = WAL; PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000;";
            await pragma.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var createHistory = connection.CreateCommand())
        {
            createHistory.CommandText = "CREATE TABLE IF NOT EXISTS schema_migrations (version INTEGER NOT NULL PRIMARY KEY, applied_at_utc TEXT NOT NULL);";
            await createHistory.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var readVersion = connection.CreateCommand();
        readVersion.CommandText = "SELECT COALESCE(MAX(version), 0) FROM schema_migrations;";
        var currentVersion = Convert.ToInt32(await readVersion.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
        if (currentVersion >= 14)
        {
            await EnsureLocalInstallationAsync(cancellationToken);
            return;
        }

        if (currentVersion < 1)
        {
            var migrationSql = await ReadMigrationAsync("0001_initial.sql", cancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await using (var migrate = connection.CreateCommand())
            {
                migrate.Transaction = transaction;
                migrate.CommandText = migrationSql;
                await migrate.ExecuteNonQueryAsync(cancellationToken);
            }

            await MarkMigrationAsync(connection, transaction, 1, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            currentVersion = 1;
        }

        if (currentVersion < 2)
        {
            var migrationSql = await ReadMigrationAsync("0002_roster_import_rows.sql", cancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await using (var migrate = connection.CreateCommand())
            {
                migrate.Transaction = transaction;
                migrate.CommandText = migrationSql;
                await migrate.ExecuteNonQueryAsync(cancellationToken);
            }

            await MarkMigrationAsync(connection, transaction, 2, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            currentVersion = 2;
        }

        if (currentVersion < 3)
        {
            var migrationSql = await ReadMigrationAsync("0003_smart_shooter_source_paths.sql", cancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await using (var migrate = connection.CreateCommand())
            {
                migrate.Transaction = transaction;
                migrate.CommandText = migrationSql;
                await migrate.ExecuteNonQueryAsync(cancellationToken);
            }

            await MarkMigrationAsync(connection, transaction, 3, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            currentVersion = 3;
        }

        if (currentVersion < 4)
        {
            var migrationSql = await ReadMigrationAsync("0004_image_review_roles.sql", cancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await using (var migrate = connection.CreateCommand())
            {
                migrate.Transaction = transaction;
                migrate.CommandText = migrationSql;
                await migrate.ExecuteNonQueryAsync(cancellationToken);
            }

            await MarkMigrationAsync(connection, transaction, 4, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            currentVersion = 4;
        }

        if (currentVersion < 5)
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await using var migrate = connection.CreateCommand();
            migrate.Transaction = transaction;
            migrate.CommandText = await ReadMigrationAsync("0005_team_individual.sql", cancellationToken);
            await migrate.ExecuteNonQueryAsync(cancellationToken);
            await MarkMigrationAsync(connection, transaction, 5, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        if (currentVersion < 6)
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await using var migrate = connection.CreateCommand();
            migrate.Transaction = transaction;
            migrate.CommandText = await ReadMigrationAsync("0006_fast_capture.sql", cancellationToken);
            await migrate.ExecuteNonQueryAsync(cancellationToken);
            await MarkMigrationAsync(connection, transaction, 6, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        if (currentVersion < 7)
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await using var migrate = connection.CreateCommand();
            migrate.Transaction = transaction;
            migrate.CommandText = await ReadMigrationAsync("0007_fast_roster_order.sql", cancellationToken);
            await migrate.ExecuteNonQueryAsync(cancellationToken);
            await MarkMigrationAsync(connection, transaction, 7, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        if (currentVersion < 8)
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await using var migrate = connection.CreateCommand();
            migrate.Transaction = transaction;
            migrate.CommandText = await ReadMigrationAsync("0008_individual_primary_copy.sql", cancellationToken);
            await migrate.ExecuteNonQueryAsync(cancellationToken);
            await MarkMigrationAsync(connection, transaction, 8, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        if (currentVersion < 9)
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await using var migrate = connection.CreateCommand();
            migrate.Transaction = transaction;
            migrate.CommandText = await ReadMigrationAsync("0009_fast_performance_details.sql", cancellationToken);
            await migrate.ExecuteNonQueryAsync(cancellationToken);
            await MarkMigrationAsync(connection, transaction, 9, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        if (currentVersion < 10)
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await using var migrate = connection.CreateCommand();
            migrate.Transaction = transaction;
            migrate.CommandText = await ReadMigrationAsync("0010_fast_primary_marker.sql", cancellationToken);
            await migrate.ExecuteNonQueryAsync(cancellationToken);
            await MarkMigrationAsync(connection, transaction, 10, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        if (currentVersion < 11)
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await using var migrate = connection.CreateCommand();
            migrate.Transaction = transaction;
            migrate.CommandText = await ReadMigrationAsync("0011_fast_schedule_groups.sql", cancellationToken);
            await migrate.ExecuteNonQueryAsync(cancellationToken);
            await MarkMigrationAsync(connection, transaction, 11, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        if (currentVersion < 12)
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await using var migrate = connection.CreateCommand();
            migrate.Transaction = transaction;
            migrate.CommandText = await ReadMigrationAsync("0012_action_capture_timing.sql", cancellationToken);
            await migrate.ExecuteNonQueryAsync(cancellationToken);
            await MarkMigrationAsync(connection, transaction, 12, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        if (currentVersion < 13)
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await using var migrate = connection.CreateCommand();
            migrate.Transaction = transaction;
            migrate.CommandText = await ReadMigrationAsync("0013_field_output.sql", cancellationToken);
            await migrate.ExecuteNonQueryAsync(cancellationToken);
            await MarkMigrationAsync(connection, transaction, 13, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        if (currentVersion < 14)
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await using var migrate = connection.CreateCommand();
            migrate.Transaction = transaction;
            migrate.CommandText = await ReadMigrationAsync("0014_fast_optional_roles.sql", cancellationToken);
            await migrate.ExecuteNonQueryAsync(cancellationToken);
            await MarkMigrationAsync(connection, transaction, 14, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        await EnsureLocalInstallationAsync(cancellationToken);
        if (currentVersion < 13)
        {
            var inferredStation = "s" + PilotCapture.Application.FastCapture.CaptureFileNames.Station(Environment.MachineName);
            if (StationCodes.IsSupported(inferredStation) && !await dbContext.CaptureSessions.AnyAsync(s => s.EndedAtUtc == null, cancellationToken))
            {
                var installation = await dbContext.LocalInstallations.SingleAsync(cancellationToken);
                installation.StationCode = inferredStation;
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }
    }

    private static async Task MarkMigrationAsync(
        System.Data.Common.DbConnection connection,
        System.Data.Common.DbTransaction transaction,
        int version,
        CancellationToken cancellationToken)
    {
        await using var mark = connection.CreateCommand();
        mark.Transaction = transaction;
        mark.CommandText = "INSERT INTO schema_migrations(version, applied_at_utc) VALUES ($version, $appliedAt);";
        var versionParameter = mark.CreateParameter();
        versionParameter.ParameterName = "$version";
        versionParameter.Value = version;
        mark.Parameters.Add(versionParameter);
        var timeParameter = mark.CreateParameter();
        timeParameter.ParameterName = "$appliedAt";
        timeParameter.Value = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        mark.Parameters.Add(timeParameter);
        await mark.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task EnsureLocalInstallationAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.LocalInstallations.AnyAsync(cancellationToken))
            return;

        dbContext.LocalInstallations.Add(LocalInstallation.Create(StationCodes.IsSupported("s" + PilotCapture.Application.FastCapture.CaptureFileNames.Station(Environment.MachineName))
            ? "s" + PilotCapture.Application.FastCapture.CaptureFileNames.Station(Environment.MachineName) : "s10", DateTimeOffset.UtcNow));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task<string> ReadMigrationAsync(string fileName, CancellationToken cancellationToken)
    {
        var assembly = typeof(DatabaseInitializer).Assembly;
        var resourceName = assembly.GetManifestResourceNames()
            .Single(x => x.EndsWith(fileName, StringComparison.Ordinal));
        await using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded migration resource '{resourceName}' was not found.");
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}




