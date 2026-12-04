using System.Data;
using Dapper;
using TaxCalculator.Core.Domain;

namespace TaxCalculator.Infrastructure.Data;

internal static class DapperConfiguration
{
    private static int _configured;

    public static void Configure()
    {
        if (Interlocked.Exchange(ref _configured, 1) == 1)
        {
            return;
        }

        SqlMapper.AddTypeHandler(new DateOnlyHandler());
        SqlMapper.AddTypeHandler(new NullableDateOnlyHandler());
    }

    private sealed class DateOnlyHandler : SqlMapper.TypeHandler<DateOnly>
    {
        public override void SetValue(IDbDataParameter parameter, DateOnly value)
        {
            parameter.DbType = DbType.Date;
            parameter.Value = value.ToDateTime(TimeOnly.MinValue);
        }

        public override DateOnly Parse(object value) => value switch
        {
            DateOnly date => date,
            DateTime dateTime => DateOnly.FromDateTime(dateTime),
            _ => throw new DataException($"Cannot convert {value.GetType()} to DateOnly.")
        };
    }

    private sealed class NullableDateOnlyHandler : SqlMapper.TypeHandler<DateOnly?>
    {
        public override void SetValue(IDbDataParameter parameter, DateOnly? value)
        {
            parameter.DbType = DbType.Date;
            parameter.Value = value?.ToDateTime(TimeOnly.MinValue) ?? (object)DBNull.Value;
        }

        public override DateOnly? Parse(object value) => value switch
        {
            null or DBNull => null,
            DateOnly date => date,
            DateTime dateTime => DateOnly.FromDateTime(dateTime),
            _ => throw new DataException($"Cannot convert {value.GetType()} to DateOnly.")
        };
    }
}

/// <summary>Translates enums to the short codes stored in CHAR(3) columns.</summary>
internal static class DbCodes
{
    public static string From(TaxRegion region) => region switch
    {
        TaxRegion.RestOfUk => "RUK",
        TaxRegion.Scotland => "SCO",
        _ => throw new ArgumentOutOfRangeException(nameof(region), region, null)
    };

    public static TaxRegion ToTaxRegion(string code) => code switch
    {
        "RUK" => TaxRegion.RestOfUk,
        "SCO" => TaxRegion.Scotland,
        _ => throw new DataException($"Unknown tax region code '{code}'.")
    };

    public static IncomeClass ToIncomeClass(string code) => code switch
    {
        "NSI" => IncomeClass.NonSavings,
        "PRP" => IncomeClass.Property,
        "SAV" => IncomeClass.Savings,
        "DIV" => IncomeClass.Dividends,
        _ => throw new DataException($"Unknown income class code '{code}'.")
    };
}
