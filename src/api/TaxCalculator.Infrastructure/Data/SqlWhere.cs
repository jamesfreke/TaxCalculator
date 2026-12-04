using Dapper;

namespace TaxCalculator.Infrastructure.Data;

/// <summary>
/// Builds a WHERE clause from only the filters that were supplied. Values are always parameters;
/// only fixed SQL fragments written in the repositories are concatenated.
/// </summary>
internal sealed class SqlWhere
{
    private readonly List<string> _clauses = [];

    public DynamicParameters Parameters { get; } = new();

    public SqlWhere Add(string clause)
    {
        _clauses.Add(clause);
        return this;
    }

    public SqlWhere Add(string clause, string parameterName, object? value)
    {
        _clauses.Add(clause);
        Parameters.Add(parameterName, value);
        return this;
    }

    public SqlWhere AddIf(bool condition, string clause, string parameterName, object? value) =>
        condition ? Add(clause, parameterName, value) : this;

    public override string ToString() => "WHERE " + string.Join(" AND ", _clauses);
}
