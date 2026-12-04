using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TaxCalculator.Core.Services;
using TaxCalculator.Core.Tax;
using TaxCalculator.Core.Tax.Calculators;

namespace TaxCalculator.Core;

public static class DependencyInjection
{
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        // The calculators are stateless, so one instance of each is shared.
        services.AddSingleton<IBandAllocator, BandAllocator>();
        services.AddSingleton<ITradingProfitCalculator, TradingProfitCalculator>();
        services.AddSingleton<IPensionReliefCalculator, PensionReliefCalculator>();
        services.AddSingleton<IPersonalAllowanceCalculator, PersonalAllowanceCalculator>();
        services.AddSingleton<IIncomeTaxCalculator, IncomeTaxCalculator>();
        services.AddSingleton<INationalInsuranceCalculator, NationalInsuranceCalculator>();
        services.AddSingleton<IStudentLoanCalculator, StudentLoanCalculator>();
        services.AddSingleton<IPaymentOnAccountCalculator, PaymentOnAccountCalculator>();
        services.AddSingleton<ITaxCalculationEngine, TaxCalculationEngine>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IClientService, ClientService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<IExpenseService, ExpenseService>();
        services.AddScoped<IOtherIncomeService, OtherIncomeService>();
        services.AddScoped<IPensionContributionService, PensionContributionService>();
        services.AddScoped<ITaxCalculationService, TaxCalculationService>();
        services.AddScoped<IReferenceDataService, ReferenceDataService>();

        return services;
    }
}
