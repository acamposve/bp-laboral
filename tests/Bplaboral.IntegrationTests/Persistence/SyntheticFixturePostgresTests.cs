using Bplaboral.IntegrationTests.Persistence;
using Bplaboral.TestHarness.Synthetic;

using Npgsql;

using NpgsqlTypes;

namespace Bplaboral.IntegrationTests;

public sealed class SyntheticFixturePostgresTests
{
    [SkippableFact]
    public async Task GeneratedJsonFixtures_LoadIntoAnEphemeralPostgresSchema()
    {
        PostgresTestDatabase.EnsureAvailable();

        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();

        await using (var create = connection.CreateCommand())
        {
            create.CommandText =
                """
                CREATE SCHEMA synthetic_fixture;
                CREATE TABLE synthetic_fixture.manifests (
                    fixture_path text PRIMARY KEY,
                    payload jsonb NOT NULL
                )
                """;
            await create.ExecuteNonQueryAsync();
        }

        IReadOnlyDictionary<string, string> generated = SyntheticDatasetGenerator.GenerateAll();
        KeyValuePair<string, string>[] jsonFixtures = generated
            .Where(file => string.Equals(Path.GetExtension(file.Key), ".json", StringComparison.Ordinal))
            .ToArray();

        foreach ((string path, string json) in jsonFixtures)
        {
            await using var insert = connection.CreateCommand();
            insert.CommandText =
                "INSERT INTO synthetic_fixture.manifests (fixture_path, payload) VALUES (@path, @payload)";
            insert.Parameters.Add("path", NpgsqlDbType.Text).Value = path;
            insert.Parameters.Add("payload", NpgsqlDbType.Jsonb).Value = json;
            await insert.ExecuteNonQueryAsync();
        }

        await using var count = connection.CreateCommand();
        count.CommandText = "SELECT count(*) FROM synthetic_fixture.manifests";
        Assert.Equal((long)jsonFixtures.Length, (long)(await count.ExecuteScalarAsync())!);

        await using var query = connection.CreateCommand();
        query.CommandText =
            """
            SELECT payload->>'scenario_id'
            FROM synthetic_fixture.manifests
            WHERE fixture_path = @path
            """;
        query.Parameters.Add("path", NpgsqlDbType.Text).Value = "FIX-CA1-ADMIN.json";
        Assert.Equal("FIX-CA1-ADMIN", await query.ExecuteScalarAsync());
    }
}