-- 2026/27 (6 April 2026 to 5 April 2027)
-- Changes from 2025/26: dividend ordinary/upper rates +2 points, Scottish starter/basic thresholds raised,
-- Class 2 voluntary rate and small profits threshold uprated, student loan thresholds uprated, Plan 5 begins.
INSERT dbo.TaxYears (
    TaxYearId, Label, StartDate, EndDate,
    PersonalAllowance, PersonalAllowanceTaperThreshold, TradingAllowance,
    Class4LowerProfitsLimit, Class4UpperProfitsLimit, Class4MainRate, Class4AdditionalRate,
    Class2SmallProfitsThreshold, Class2WeeklyRate,
    StartingRateForSavingsLimit, PersonalSavingsAllowanceBasic, PersonalSavingsAllowanceHigher, DividendAllowance,
    PensionReliefAtSourceRate, PensionAnnualAllowance, PensionMinimumReliefAmount,
    StudentLoanUnearnedIncomeLimit, PaymentOnAccountThreshold, PaymentOnAccountAtSourcePercent)
VALUES (
    2026, '2026/27', '2026-04-06', '2027-04-05',
    12570, 100000, 1000,
    12570, 50270, 0.06, 0.02,
    7105, 3.65,
    5000, 1000, 500, 500,
    0.20, 60000, 3600,
    2000, 1000, 0.80);

INSERT dbo.IncomeTaxBands (TaxYearId, TaxRegime, IncomeClass, BandName, LowerLimit, UpperLimit, Rate, IsBasicRateBand, SortOrder) VALUES
 -- England, Wales and Northern Ireland: non-savings income
 (2026, 'RUK', 'NSI', N'Basic rate',        0,      37700,  0.20,   1, 1),
 (2026, 'RUK', 'NSI', N'Higher rate',       37700,  125140, 0.40,   0, 2),
 (2026, 'RUK', 'NSI', N'Additional rate',   125140, NULL,   0.45,   0, 3),
 -- Scotland: non-savings income
 (2026, 'SCO', 'NSI', N'Starter rate',      0,      3967,   0.19,   0, 1),
 (2026, 'SCO', 'NSI', N'Basic rate',        3967,   16956,  0.20,   1, 2),
 (2026, 'SCO', 'NSI', N'Intermediate rate', 16956,  31092,  0.21,   0, 3),
 (2026, 'SCO', 'NSI', N'Higher rate',       31092,  62430,  0.42,   0, 4),
 (2026, 'SCO', 'NSI', N'Advanced rate',     62430,  125140, 0.45,   0, 5),
 (2026, 'SCO', 'NSI', N'Top rate',          125140, NULL,   0.48,   0, 6),
 -- UK-wide savings
 (2026, 'RUK', 'SAV', N'Basic rate',        0,      37700,  0.20,   1, 1),
 (2026, 'RUK', 'SAV', N'Higher rate',       37700,  125140, 0.40,   0, 2),
 (2026, 'RUK', 'SAV', N'Additional rate',   125140, NULL,   0.45,   0, 3),
 -- UK-wide dividends
 (2026, 'RUK', 'DIV', N'Ordinary rate',     0,      37700,  0.1075, 1, 1),
 (2026, 'RUK', 'DIV', N'Upper rate',        37700,  125140, 0.3575, 0, 2),
 (2026, 'RUK', 'DIV', N'Additional rate',   125140, NULL,   0.3935, 0, 3);

INSERT dbo.StudentLoanThresholds (TaxYearId, StudentLoanPlanId, AnnualThreshold, Rate) VALUES
 (2026, 1, 26900, 0.09),
 (2026, 2, 29385, 0.09),
 (2026, 4, 33795, 0.09),
 (2026, 5, 25000, 0.09),
 (2026, 9, 21000, 0.06);
