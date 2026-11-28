using System.Data.OleDb;
using DungeonMarketplace.Persistence;
using Microsoft.Data.SqlClient;
using NekoLib.Data.Connection;
using NekoLib.Data.Gateway;
using NekoLib.Data.Query;

namespace DungeonMarketplace.AdoptionProbe;

internal static class QueryExperiment
{
    internal static async Task<object> Run(string fixture)
    {
        fixture = Path.GetFullPath(fixture);
        Program.Require(Path.GetFileName(fixture).StartsWith("functional-", StringComparison.Ordinal) && File.Exists(Path.Combine(fixture, "functional-fixture.json")), "Query experiment requires an existing marked consumer functional fixture.");
        var config = await FreshDemoProvisioner.LoadAsync(fixture);
        var aceBuilder = new OleDbConnectionStringBuilder { Provider = "Microsoft.ACE.OLEDB.16.0", DataSource = Path.Combine(fixture, "marketplace.accdb") };
        aceBuilder["Mode"] = "Read";
        var ace = aceBuilder.ConnectionString;
        using var accessContext = new QueryExecutionContext(new DbConnectionAbstractFactory<OleDbConnection>(ace), new AccessQueryTranslator());
        using var sqlContext = new QueryExecutionContext(new DbConnectionAbstractFactory<SqlConnection>(config.SqlConnection), new SqlServerQueryTranslator());
        var local = new DatabaseGateway(accessContext); var remote = new DatabaseGateway(sqlContext);
        var candidates = await local.GetDto<ProductRead>("SELECT [ProductId],[SourceKey],[Name],[Price],[Approved] FROM [ProductRow]", null);
        var target = candidates.OrderBy(row => row.SourceKey, StringComparer.Ordinal).First();
        var access = await Compare(local, new AccessQueryTranslator(), "ProductRow", target);
        var sql = await Compare(remote, new SqlServerQueryTranslator(), "DmpProductRow", target);
        return new { Passed = true, config.TerminalId, config.DatabaseName, SelectedIdentity = target, Access = access, SqlServer = sql, Dml = 0, HardwareTx = 0,
            Decision = "Keep QueryBuilder as an isolated adoption experiment: the equivalent parameterized simple read works on both providers/sessions; no normal query changed and no broad rewrite justified." };
    }
    private static async Task<object> Compare(DatabaseGateway gateway, IDbQueryTranslator translator, string table, ProductRead target)
    {
        using var session = await gateway.OpenSessionAsync();
        var query = new QueryBuilder().Select("ProductId", "SourceKey", "Name", "Price", "Approved").From(table)
            .Where("SourceKey", QueryOperator.Equal, target.SourceKey).Where("ProductId", QueryOperator.Equal, target.ProductId);
        var structured = (await gateway.GetDto<ProductRead>(query, session)).Single();
        var translated = translator.Translate(query.Build());
        var sql = $"SELECT [ProductId],[SourceKey],[Name],[Price],[Approved] FROM [{table}] WHERE [SourceKey]=@p1 AND [ProductId]=@p2";
        // Reverse enumeration deliberately; the ACE translator still binds by SQL occurrence.
        var parameters = new Dictionary<string, object?> { ["@p2"] = target.ProductId, ["@p1"] = target.SourceKey };
        var raw = (await gateway.GetDto<ProductRead>(sql, parameters, session)).Single();
        Program.Require(structured == raw && structured == target, "QueryBuilder and existing parameterized read must resolve the same persisted identity and facts.");
        var repeated = (await gateway.GetDto<ProductRead>(query, session)).Single();
        Program.Require(repeated == structured, "Read-only experiment must preserve all selected facts.");
        var absentId = Guid.Empty.ToString("D");
        var absentQuery = new QueryBuilder().Select("ProductId", "SourceKey", "Name", "Price", "Approved").From(table)
            .Where("SourceKey", QueryOperator.Equal, target.SourceKey).Where("ProductId", QueryOperator.Equal, absentId);
        var absentStructured = await gateway.GetDto<ProductRead>(absentQuery, session);
        var absentRaw = await gateway.GetDto<ProductRead>(sql, new Dictionary<string, object?> { ["@p2"] = absentId, ["@p1"] = target.SourceKey }, session);
        Program.Require(absentStructured.Count == 0 && absentRaw.Count == 0, "Both AND predicates must be honored: existing source key plus absent ProductId returns no rows.");
        return new { Passed = true, Table = table, Structured = structured, Parameterized = raw, SameSession = true, ReversedRawParameterEnumeration = true, ReadOnlyRepeatedProjection = repeated, AbsentStructuredCount = absentStructured.Count, AbsentRawCount = absentRaw.Count,
            Translated = new { translated.Sql, translated.Parameters, LogicalParameters = translated.LogicalParameters.Select(parameter => new { parameter.Name, parameter.Value, parameter.Table, parameter.Column, SemanticType = parameter.SemanticType?.FullName }) }, ParameterizedSql = sql, ParameterizedValues = parameters };
    }
}
public sealed record ProductRead
{
    public string ProductId { get; set; } = "";
    public string SourceKey { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int Approved { get; set; }
}
