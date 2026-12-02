using System.Data;
using System.Reflection;
using Microsoft.Data.SqlClient;

namespace ZoneRush.Data;

/// <summary>
/// The only place the website talks to SQL Server. It calls the Milestone 2 procedures,
/// functions and views (plus our t58_ helpers) and never contains business rules.
/// </summary>
public class Db
{
    private readonly string _cs;

    public Db(IConfiguration config)
    {
        _cs = config.GetConnectionString("ZoneRush")
              ?? throw new InvalidOperationException("Connection string 'ZoneRush' is missing in appsettings.json.");
    }

    /// <summary>Runs a stored procedure and returns its RETURN code (0 = success, negative = Table 3.1 codes).</summary>
    public async Task<int> Exec(string procedure, object? args = null)
    {
        await using var con = new SqlConnection(_cs);
        await using var cmd = new SqlCommand(procedure, con) { CommandType = CommandType.StoredProcedure };
        AddParams(cmd, args);
        var rc = new SqlParameter("@__rc", SqlDbType.Int) { Direction = ParameterDirection.ReturnValue };
        cmd.Parameters.Add(rc);
        await con.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
        return rc.Value is int i ? i : 0;
    }

    /// <summary>Runs a SELECT over a view or a table-valued function.</summary>
    public async Task<List<Row>> Query(string sql, object? args = null)
    {
        await using var con = new SqlConnection(_cs);
        await using var cmd = new SqlCommand(sql, con);
        AddParams(cmd, args);
        await con.OpenAsync();
        await using var rd = await cmd.ExecuteReaderAsync();
        var rows = new List<Row>();
        while (await rd.ReadAsync())
        {
            var row = new Row();
            for (var i = 0; i < rd.FieldCount; i++)
                row[rd.GetName(i)] = rd.IsDBNull(i) ? null : rd.GetValue(i);
            rows.Add(row);
        }
        return rows;
    }

    public async Task<Row?> One(string sql, object? args = null) => (await Query(sql, args)).FirstOrDefault();

    /// <summary>Runs a scalar function, e.g. SELECT dbo.CustomerLoginValidation(@u, @p).</summary>
    public async Task<object?> Scalar(string sql, object? args = null)
    {
        await using var con = new SqlConnection(_cs);
        await using var cmd = new SqlCommand(sql, con);
        AddParams(cmd, args);
        await con.OpenAsync();
        var v = await cmd.ExecuteScalarAsync();
        return v is DBNull ? null : v;
    }

    private static void AddParams(SqlCommand cmd, object? args)
    {
        if (args == null) return;
        foreach (PropertyInfo p in args.GetType().GetProperties())
        {
            var v = p.GetValue(args);
            v = v switch
            {
                DateOnly d => d.ToDateTime(TimeOnly.MinValue),
                TimeOnly t => t.ToTimeSpan(),
                string s when string.IsNullOrWhiteSpace(s) => null,
                string s => s.Trim(),
                _ => v
            };
            var prm = new SqlParameter("@" + p.Name, v ?? DBNull.Value);
            if (v is TimeSpan) prm.SqlDbType = SqlDbType.Time;
            if (v is DateTime && p.PropertyType != typeof(DateTime) && p.PropertyType != typeof(DateTime?))
                prm.SqlDbType = SqlDbType.Date;
            cmd.Parameters.Add(prm);
        }
    }
}

/// <summary>One result row, read by column name (case-insensitive).</summary>
public class Row : Dictionary<string, object?>
{
    public Row() : base(StringComparer.OrdinalIgnoreCase) { }

    public string S(string c) => TryGetValue(c, out var v) && v != null ? Convert.ToString(v) ?? "" : "";
    public int I(string c) => TryGetValue(c, out var v) && v != null ? Convert.ToInt32(v) : 0;
    public int? IN(string c) => TryGetValue(c, out var v) && v != null ? Convert.ToInt32(v) : null;
    public decimal D(string c) => TryGetValue(c, out var v) && v != null ? Convert.ToDecimal(v) : 0m;
    public decimal? DN(string c) => TryGetValue(c, out var v) && v != null ? Convert.ToDecimal(v) : null;
    public bool B(string c) => TryGetValue(c, out var v) && v != null && Convert.ToBoolean(v);
    public DateTime? T(string c) => TryGetValue(c, out var v) && v is DateTime d ? d : null;
    public TimeSpan? Time(string c) => TryGetValue(c, out var v) && v is TimeSpan t ? t : null;
    public bool Has(string c) => TryGetValue(c, out var v) && v != null;
}
