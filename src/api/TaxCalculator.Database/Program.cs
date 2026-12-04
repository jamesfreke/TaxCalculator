using TaxCalculator.Database;

// Usage: dotnet run --project src/api/TaxCalculator.Database [-- "<connection string>"]
// Falls back to the TAXCALCULATOR_CONNECTION environment variable, then to the local default SQL Server instance.
const string DefaultConnection =
    "Server=localhost;Database=TaxCalculator;Trusted_Connection=True;TrustServerCertificate=True";

var connectionString = args.FirstOrDefault()
    ?? Environment.GetEnvironmentVariable("TAXCALCULATOR_CONNECTION")
    ?? DefaultConnection;

var result = DatabaseMigrator.Upgrade(connectionString);

if (!result.Successful)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine(result.Error);
    Console.ResetColor();
    return 1;
}

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("Database is up to date.");
Console.ResetColor();
return 0;
