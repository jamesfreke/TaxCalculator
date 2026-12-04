-- Categories follow the SA103 self-employment pages. Non-allowable categories are kept so users can
-- record the spend and see it excluded from the calculation.
INSERT dbo.ExpenseCategories (Code, Name, Description, IsAllowable, SortOrder) VALUES
 ('COST_OF_GOODS',   N'Cost of goods',                     N'Goods bought for resale or used in the business',               1, 1),
 ('CIS_SUBCONTRACT', N'Construction subcontractors',       N'Construction industry payments to subcontractors',              1, 2),
 ('STAFF',           N'Staff costs',                       N'Wages, salaries and other staff costs',                         1, 3),
 ('TRAVEL',          N'Car, van and travel',               N'Fuel, parking, train fares, hotels for business trips',         1, 4),
 ('PREMISES',        N'Rent, rates, power and insurance',  N'Business premises costs and business insurance',                1, 5),
 ('REPAIRS',         N'Repairs and maintenance',           N'Repairs to business property and equipment',                    1, 6),
 ('OFFICE',          N'Phone, stationery and office',      N'Phone, internet, software, stationery and postage',             1, 7),
 ('ADVERTISING',     N'Advertising and marketing',         N'Advertising, website and marketing costs',                      1, 8),
 ('ENTERTAINMENT',   N'Business entertainment',            N'Client entertainment and hospitality (not allowable)',          0, 9),
 ('LOAN_INTEREST',   N'Interest on loans',                 N'Interest on bank and other business loans',                     1, 10),
 ('BANK_CHARGES',    N'Bank and financial charges',        N'Bank, credit card and other financial charges',                 1, 11),
 ('BAD_DEBTS',       N'Irrecoverable debts',               N'Debts written off that were included in turnover',              1, 12),
 ('PROFESSIONAL',    N'Professional fees',                 N'Accountancy, legal and other professional fees',                1, 13),
 ('DEPRECIATION',    N'Depreciation',                      N'Depreciation and loss on sale of assets (not allowable)',       0, 14),
 ('OTHER',           N'Other business expenses',           N'Other allowable business expenses',                             1, 15);

INSERT dbo.OtherIncomeTypes (OtherIncomeTypeId, Code, Name, IncomeClass, AllowsTaxDeducted, AllowsStudentLoanDeducted) VALUES
 (1, 'EMPLOYMENT',       N'Employment (PAYE)',  'NSI', 1, 1),
 (2, 'PROPERTY',         N'Rental income',      'PRP', 0, 0),
 (3, 'SAVINGS_INTEREST', N'Savings interest',   'SAV', 0, 0),
 (4, 'DIVIDENDS',        N'Dividends',          'DIV', 0, 0),
 (5, 'PENSION_INCOME',   N'Pension income',     'NSI', 1, 0),
 (6, 'OTHER',            N'Other income',       'NSI', 1, 0);

INSERT dbo.StudentLoanPlans (StudentLoanPlanId, Name, IsPostgraduate) VALUES
 (1, N'Plan 1', 0),
 (2, N'Plan 2', 0),
 (4, N'Plan 4', 0),
 (5, N'Plan 5', 0),
 (9, N'Postgraduate', 1);
