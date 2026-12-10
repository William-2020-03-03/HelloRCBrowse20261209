using Dapper;
using Npgsql;

namespace HelloRCBrowse.Server;

// One repository is enough for this learning demo. Every transaction owns its own connection.
public sealed class ObligationRepository(NpgsqlDataSource dataSource, ILogger<ObligationRepository> logger)
{
    private const string Columns = "id AS \"Id\", title AS \"Title\", compliance_status AS \"Status\", version AS \"Version\", updated_at AS \"UpdatedAt\", updated_by AS \"UpdatedBy\"";

    public async Task<bool> PingAsync(CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition("SELECT 1", cancellationToken: ct)) == 1;
    }

    public async Task InitializeAsync(CancellationToken ct)
    {
        var sql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "sql", "schema.sql"), ct);
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(sql, transaction: transaction, cancellationToken: ct));
        await transaction.CommitAsync(ct);
    }

    public async Task<IReadOnlyList<Obligation>> GetAllAsync(CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return (await connection.QueryAsync<Obligation>(new CommandDefinition($"SELECT {Columns} FROM hello_rcbrowse.obligation ORDER BY id", cancellationToken: ct))).AsList();
    }

    public async Task<IEnumerable<dynamic>> GetHistoryAsync(CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QueryAsync(new CommandDefinition("SELECT id, obligation_id, new_status, new_version, changed_at, changed_by FROM hello_rcbrowse.obligation_history ORDER BY id", cancellationToken: ct));
    }

    public async Task<BatchResult> UpdateBatchAsync(BatchEditRequest request, bool optimistic, CancellationToken ct)
    {
        var items = request.Items!.OrderBy(item => item.Id).ToArray();
        var parameters = new
        {
            Ids = items.Select(item => item.Id).ToArray(),
            Versions = items.Select(item => item.ExpectedVersion).ToArray(),
            request.Status,
            User = request.User!.Trim()
        };
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, ct);
        await SetLockTimeoutAsync(connection, transaction, ct);

        // The version predicate is part of UPDATE itself, not a preceding C# check.
        var versionPredicate = optimistic ? "AND o.version = input.expected_version" : "";
        var sql = $"""
            WITH input AS (
                SELECT * FROM unnest(@Ids::bigint[], @Versions::bigint[]) AS t(id, expected_version)
            )
            UPDATE hello_rcbrowse.obligation AS o
            SET compliance_status = @Status, version = o.version + 1, updated_at = now(), updated_by = @User
            FROM input
            WHERE o.id = input.id {versionPredicate}
            RETURNING o.id AS "Id", o.title AS "Title", o.compliance_status AS "Status", o.version AS "Version", o.updated_at AS "UpdatedAt", o.updated_by AS "UpdatedBy";
            """;
        var rows = (await connection.QueryAsync<Obligation>(new CommandDefinition(sql, parameters, transaction, cancellationToken: ct))).AsList();
        if (rows.Count != items.Length)
        {
            await transaction.RollbackAsync(ct);
            throw new BatchConflictException("存在缺失记录或版本冲突，整批未保存。请重新读取记录及版本。");
        }
        await WriteHistoryAsync(connection, transaction, rows, ct);
        await transaction.CommitAsync(ct);
        return new BatchResult(rows.Count, rows.OrderBy(row => row.Id).ToList());
    }

    public async Task<BatchResult> UpdatePessimisticAsync(PessimisticEditRequest request, CancellationToken ct)
    {
        var ids = request.Ids!.Order().ToArray();
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, ct);
        await SetLockTimeoutAsync(connection, transaction, ct);
        var nowait = request.Nowait ? "NOWAIT" : "";
        var lockSql = $"SELECT {Columns} FROM hello_rcbrowse.obligation WHERE id = ANY(@Ids::bigint[]) ORDER BY id FOR UPDATE {nowait}";
        var lockParameters = new
        {
            Ids = ids
        };
        var lockedRows = (await connection.QueryAsync<Obligation>(new CommandDefinition(lockSql, lockParameters, transaction, cancellationToken: ct))).AsList();
        if (lockedRows.Count != ids.Length)
        {
            await transaction.RollbackAsync(ct);
            throw new BatchConflictException("存在缺失记录，整批未保存。");
        }
        logger.LogInformation("User {User} acquired row locks for IDs {Ids}; holding for {Seconds}s", request.User, string.Join(',', ids), request.HoldSeconds);
        // Learning-only pause: it occurs after row locks are acquired and is bounded to 10 seconds.
        if (request.HoldSeconds > 0)
        {
            await Task.Delay(TimeSpan.FromSeconds(request.HoldSeconds), ct);
        }

        var updateSql = $"UPDATE hello_rcbrowse.obligation SET compliance_status = @Status, version = version + 1, updated_at = now(), updated_by = @User WHERE id = ANY(@Ids::bigint[]) RETURNING {Columns}";
        var updateParameters = new
        {
            Ids = ids,
            request.Status,
            User = request.User!.Trim()
        };
        var rows = (await connection.QueryAsync<Obligation>(new CommandDefinition(updateSql, updateParameters, transaction, cancellationToken: ct))).AsList();
        await WriteHistoryAsync(connection, transaction, rows, ct);
        await transaction.CommitAsync(ct);
        return new BatchResult(rows.Count, rows.OrderBy(row => row.Id).ToList());
    }

    private static Task<int> SetLockTimeoutAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken ct)
    {
        return connection.ExecuteAsync(new CommandDefinition("SET LOCAL lock_timeout = '3s'", transaction: transaction, cancellationToken: ct));
    }

    private static Task<int> WriteHistoryAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, List<Obligation> rows, CancellationToken ct)
    {
        const string sql = """
            INSERT INTO hello_rcbrowse.obligation_history (obligation_id, new_status, new_version, changed_at, changed_by)
            SELECT id, status, version, now(), changed_by
            FROM unnest(@Ids::bigint[], @Statuses::integer[], @Versions::bigint[], @Users::text[]) AS t(id, status, version, changed_by);
            """;
        var parameters = new
        {
            Ids = rows.Select(row => row.Id).ToArray(),
            Statuses = rows.Select(row => row.Status).ToArray(),
            Versions = rows.Select(row => row.Version).ToArray(),
            Users = rows.Select(row => row.UpdatedBy).ToArray()
        };
        return connection.ExecuteAsync(new CommandDefinition(sql, parameters, transaction, cancellationToken: ct));
    }
}
