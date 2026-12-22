using System.Threading.Tasks;
using Puthukkon.Analyzers.Data;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK060Tests : HintTests<PTK060_ReaderMappingLoopAnalyzer>
{
    protected override string Positive => """
        using System.Collections.Generic;
        using System.Data;
        using System.Data.SqlClient;
        using System.Threading.Tasks;
        class Port { public int Id { get; set; } public string Name { get; set; } = ""; }
        class C
        {
            void Sync(IDataReader reader, List<Port> ports)
            {
                {|PTK060:while (reader.Read())|}
                {
                    ports.Add(new Port { Id = (int)reader["Id"], Name = (string)reader["Name"] });
                }
            }
            async Task Async(SqlDataReader reader, List<Port> ports)
            {
                {|PTK060:while (await reader.ReadAsync().ConfigureAwait(false))|}
                {
                    var p = new Port();
                    p.Id = reader.GetInt32(0);
                    p.Name = reader.GetString(1);
                    ports.Add(p);
                }
            }
        }
        """;

    [Fact]
    public Task Ignores_other_loops() => Check("""
        using System.Collections.Generic;
        using System.Data;
        class Port { public int Id { get; set; } }
        class Custom { public bool Read() => false; public object this[string s] => s; }
        class C
        {
            void M(IDataReader reader, Custom custom, List<int> ids)
            {
                while (reader.Read()) ids.Add(reader.GetInt32(0) + reader.GetInt32(1));
                while (reader.Read()) { var p = new Port { Id = reader.GetInt32(0) }; }
                while (custom.Read()) { var p = new Port { Id = (int)custom["a"] + (int)custom["b"] }; }
                while (!reader.IsClosed) { var p = new Port { Id = reader.GetInt32(0) + reader.GetInt32(1) }; }
            }
        }
        """);

    [Fact]
    public Task Works_on_net472() => Check("""
        class P { public int A, B; }
        class C { void M(System.Data.IDataReader r) { {|PTK060:while (r.Read())|} { var p = new P { A = r.GetInt32(0), B = r.GetInt32(1) }; } } }
        """, Target.Net472);
}

public class PTK061Tests : HintTests<PTK061_ConcatenatedSqlAnalyzer>
{
    protected override string Positive => """
        using System.Data;
        using System.Data.SqlClient;
        class C
        {
            void M(SqlCommand cmd, IDbCommand any, string code, object o, SqlConnection cn)
            {
                cmd.CommandText = {|PTK061:"SELECT * FROM Ports WHERE Code = '" + code + "'"|};
                any.CommandText = {|PTK061:$"SELECT * FROM Ports WHERE Code = '{code}'"|};
                cmd.CommandText = {|PTK061:string.Format("SELECT {0} {1} {2} {3}", 1, 2, 3, o)|};
                var sql = {|PTK061:"SELECT " + code|};
                using var a = new SqlCommand(sql, cn);
                using var b = new SqlDataAdapter({|PTK061:"SELECT " + 1 + $"{code}"|}, cn);
            }
        }
        """;

    [Fact]
    public Task Ignores_constants_and_safe_values() => Check("""
        using System;
        using System.Data.SqlClient;
        class Other { public string CommandText { get; set; } = ""; }
        class C
        {
            const string Table = "Ports";
            static readonly string Schema = "dbo";
            void M(SqlCommand cmd, int id, Guid g, DayOfWeek day, string code, Other other, int? maybe)
            {
                cmd.CommandText = "SELECT * FROM " + Table + " WHERE Id = @id";
                cmd.CommandText = $"SELECT * FROM {Schema}.{Table} WHERE Id = {id} AND G = '{g}' AND D = {(int)day} AND X = {maybe}";
                cmd.CommandText = code;
                other.CommandText = "SELECT " + code;
                var sql = "SELECT 1" + code;
                sql = "SELECT 2";
                cmd.CommandText = sql;
            }
        }
        """);

    [Fact]
    public Task Works_on_net472() => Check(
        "class C { void M(System.Data.IDbCommand c, string s) { c.CommandText = {|PTK061:\"DELETE \" + s|}; } }", Target.Net472);
}
