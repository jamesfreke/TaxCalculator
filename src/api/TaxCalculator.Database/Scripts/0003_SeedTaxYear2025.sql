-- 2025/26 (6 April 2025 to 5 April 2026)
INSERT dbo.TaxYears (
    TaxYearId, Label, StartDate, EndDate,
    PersonalAllowance, PersonalAllowanceTaperThreshold, TradingAllowance,
    Class4LowerProfitsLimit, Class4UpperProfitsLimit, Class4MainRate, Class4AdditionalRate,
    Class2SmallProfitsThreshold, Class2WeeklyRate,
    StartingRateForSavingsLimit, PersonalSavingsAllowanceBasic, PersonalSavingsAllowanceHigher, DividendAllowance,
    PensionReliefAtSourceRate, PensionAnnualAllowance, PensionMinimumReliefAmount,
    StudentLoanUnearnedIncomeLimit, PaymentOnAccountThreshold, PaymentOnAccountAtSourcePercent)
VALUES (
    2025, '2025/26', '2025-04-06', '2026-04-05',
    12570, 100000, 1000,
    12570, 50270, 0.06, 0.02,
    6845, 3.50,
    5000, 1000, 500, 500,
    0.20, 60000, 3600,
    2000, 1000, 0.80);

INSERT dbo.IncomeTaxBands (TaxYearId, TaxRegime, IncomeClass, BandName, LowerLimit, UpperLimit, Rate, IsBasicRateBand, SortOrder) VALUES
 -- England, Wales and Northern Ireland: non-savings income
 (2025, 'RUK', 'NSI', N'Basic rate',        0,      37700,  0.20,   1, 1),
 (2025, 'RUK', 'NSI', N'Higher rate',       37700,  125140, 0.40,   0, 2),
 (2025, 'RUK', 'NSI', N'Additional rate',   125140, NULL,   0.45,   0, 3),
 -- Scotland: non-savings income
 (2025, 'SCO', 'NSI', N'Starter rate',      0,      2827,   0.19,   0, 1),
 (2025, 'SCO', 'NSI', N'Basic rate',        2827,   14921,  0.20,   1, 2),
 (2025, 'SCO', 'NSI', N'Intermediate rate', 14921,  31092,  0.21,   0, 3),
 (2025, 'SCO', 'NSI', N'Higher rate',       31092,  62430,  0.42,   0, 4),
 (2025, 'SCO', 'NSI', N'Advanced rate',     62430,  125140, 0.45,   0, 5),
 (2025, 'SCO', 'NSI', N'Top rate',          125140, NULL,   0.48,   0, 6),
 -- UK-wide savings
 (2025, 'RUK', 'SAV', N'Basic rate',        0,      37700,  0.20,   1, 1),
 (2025, 'RUK', 'SAV', N'Higher rate',       37700,  125140, 0.40,   0, 2),
 (2025, 'RUK', 'SAV', N'Additional rate',   125140, NULL,   0.45,   0, 3),
 -- UK-wide dividends
 (2025, 'RUK', 'DIV', N'Ordinary rate',     0,      37700,  0.0875, 1, 1),
 (2025, 'RUK', 'DIV', N'Upper rate',        37700,  125140, 0.3375, 0, 2),
 (2025, 'RUK', 'DIV', N'Additional rate',   125140, NULL,   0.3935, 0, 3);

-- Plan 5 repayments do not start until April 2026, so there is no 2025/26 threshold for it.
INSERT dbo.StudentLoanThresholds (TaxYearId, StudentLoanPlanId, AnnualThreshold, Rate) VALUES
 (2025, 1, 26065, 0.09),
 (2025, 2, 28470, 0.09),
 (2025, 4, 32745, 0.09),
 (2025, 9, 21000, 0.06);
