using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace NewYear.Infrastructure.Data;

public interface ISqlExecutor
{
    Task<IReadOnlyList<T>> QueryAsync<T>(string sp, object? param = null, CancellationToken ct = default);
    Task<T?> QueryFirstAsync<T>(string sp, object? param = null, CancellationToken ct = default);
    Task<int> ExecuteAsync(string sp, object? param = null, CancellationToken ct = default);
}

/// <summary>จุดเดียวที่คุยกับฐานข้อมูล เรียก Stored Procedure เท่านั้น</summary>
public sealed class SqlExecutor(IConfiguration config) : ISqlExecutor
{
    private readonly string _cs = config.GetConnectionString("Default")!;

    private static CommandDefinition Cmd(string sp, object? p, CancellationToken ct) =>
        new(sp, p, commandType: CommandType.StoredProcedure, commandTimeout: 60, cancellationToken: ct);

    public async Task<IReadOnlyList<T>> QueryAsync<T>(string sp, object? p = null, CancellationToken ct = default)
    {
        await using var conn = new SqlConnection(_cs);
        return (await conn.QueryAsync<T>(Cmd(sp, p, ct))).AsList();
    }

    public async Task<T?> QueryFirstAsync<T>(string sp, object? p = null, CancellationToken ct = default)
    {
        await using var conn = new SqlConnection(_cs);
        return await conn.QueryFirstOrDefaultAsync<T>(Cmd(sp, p, ct));
    }

    public async Task<int> ExecuteAsync(string sp, object? p = null, CancellationToken ct = default)
    {
        await using var conn = new SqlConnection(_cs);
        return await conn.ExecuteAsync(Cmd(sp, p, ct));
    }
}
