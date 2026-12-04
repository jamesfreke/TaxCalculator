------------------------------------------------------------------
-- Users and authentication
------------------------------------------------------------------
CREATE TABLE dbo.Users (
    UserId          INT IDENTITY(1,1)  NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    Email           NVARCHAR(256)      NOT NULL,
    PasswordHash    NVARCHAR(512)      NOT NULL,
    FirstName       NVARCHAR(100)      NOT NULL,
    LastName        NVARCHAR(100)      NOT NULL,
    TaxRegion       CHAR(3)            NOT NULL,  -- RUK = England, Wales or NI; SCO = Scotland
    CreatedAt       DATETIME2(0)       NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt       DATETIME2(0)       NULL,
    LastLoginAt     DATETIME2(0)       NULL,
    CONSTRAINT UQ_Users_Email UNIQUE (Email),
    CONSTRAINT CK_Users_TaxRegion CHECK (TaxRegion IN ('RUK', 'SCO'))
);

CREATE TABLE dbo.RefreshTokens (
    RefreshTokenId  INT IDENTITY(1,1)  NOT NULL CONSTRAINT PK_RefreshTokens PRIMARY KEY,
    UserId          INT                NOT NULL CONSTRAINT FK_RefreshTokens_Users REFERENCES dbo.Users (UserId) ON DELETE CASCADE,
    TokenHash       VARBINARY(32)      NOT NULL,  -- SHA-256 of the token; the raw token is never stored
    ExpiresAt       DATETIME2(0)       NOT NULL,
    RevokedAt       DATETIME2(0)       NULL,
    CreatedAt       DATETIME2(0)       NOT NULL CONSTRAINT DF_RefreshTokens_CreatedAt DEFAULT (SYSUTCDATETIME())
);
CREATE UNIQUE INDEX UX_RefreshTokens_TokenHash ON dbo.RefreshTokens (TokenHash);
CREATE INDEX IX_RefreshTokens_UserId ON dbo.RefreshTokens (UserId);

------------------------------------------------------------------
-- Reference data: tax rules per tax year
------------------------------------------------------------------
CREATE TABLE dbo.TaxYears (
    TaxYearId                       SMALLINT       NOT NULL CONSTRAINT PK_TaxYears PRIMARY KEY,  -- start year, e.g. 2025 = 2025/26
    Label                           CHAR(7)        NOT NULL,
    StartDate                       DATE           NOT NULL,
    EndDate                         DATE           NOT NULL,
    PersonalAllowance               DECIMAL(18,2)  NOT NULL,
    PersonalAllowanceTaperThreshold DECIMAL(18,2)  NOT NULL,
    TradingAllowance                DECIMAL(18,2)  NOT NULL,
    Class4LowerProfitsLimit         DECIMAL(18,2)  NOT NULL,
    Class4UpperProfitsLimit         DECIMAL(18,2)  NOT NULL,
    Class4MainRate                  DECIMAL(5,4)   NOT NULL,
    Class4AdditionalRate            DECIMAL(5,4)   NOT NULL,
    Class2SmallProfitsThreshold     DECIMAL(18,2)  NOT NULL,
    Class2WeeklyRate                DECIMAL(18,2)  NOT NULL,
    StartingRateForSavingsLimit     DECIMAL(18,2)  NOT NULL,
    PersonalSavingsAllowanceBasic   DECIMAL(18,2)  NOT NULL,
    PersonalSavingsAllowanceHigher  DECIMAL(18,2)  NOT NULL,
    DividendAllowance               DECIMAL(18,2)  NOT NULL,
    PensionReliefAtSourceRate       DECIMAL(5,4)   NOT NULL,
    PensionAnnualAllowance          DECIMAL(18,2)  NOT NULL,
    PensionMinimumReliefAmount      DECIMAL(18,2)  NOT NULL,
    StudentLoanUnearnedIncomeLimit  DECIMAL(18,2)  NOT NULL,
    PaymentOnAccountThreshold       DECIMAL(18,2)  NOT NULL,
    PaymentOnAccountAtSourcePercent DECIMAL(5,4)   NOT NULL,
    CONSTRAINT UQ_TaxYears_Label UNIQUE (Label),
    CONSTRAINT CK_TaxYears_Dates CHECK (EndDate > StartDate)
);

-- Limits are amounts of taxable income (after the personal allowance).
-- TaxRegime selects the band set; savings (SAV) and dividend (DIV) bands only exist for RUK
-- because they are UK-wide, Scottish taxpayers included. Property (PRP) falls back to NSI when absent.
CREATE TABLE dbo.IncomeTaxBands (
    IncomeTaxBandId INT IDENTITY(1,1)  NOT NULL CONSTRAINT PK_IncomeTaxBands PRIMARY KEY,
    TaxYearId       SMALLINT           NOT NULL CONSTRAINT FK_IncomeTaxBands_TaxYears REFERENCES dbo.TaxYears (TaxYearId),
    TaxRegime       CHAR(3)            NOT NULL,
    IncomeClass     CHAR(3)            NOT NULL,
    BandName        NVARCHAR(50)       NOT NULL,
    LowerLimit      DECIMAL(18,2)      NOT NULL,
    UpperLimit      DECIMAL(18,2)      NULL,      -- NULL = no upper limit
    Rate            DECIMAL(5,4)       NOT NULL,
    IsBasicRateBand BIT                NOT NULL,  -- pension relief extends this band and every limit above it
    SortOrder       TINYINT            NOT NULL,
    CONSTRAINT UQ_IncomeTaxBands UNIQUE (TaxYearId, TaxRegime, IncomeClass, SortOrder),
    CONSTRAINT CK_IncomeTaxBands_Regime CHECK (TaxRegime IN ('RUK', 'SCO')),
    CONSTRAINT CK_IncomeTaxBands_Class CHECK (IncomeClass IN ('NSI', 'PRP', 'SAV', 'DIV')),
    CONSTRAINT CK_IncomeTaxBands_Limits CHECK (UpperLimit IS NULL OR UpperLimit > LowerLimit)
);

CREATE TABLE dbo.ExpenseCategories (
    ExpenseCategoryId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ExpenseCategories PRIMARY KEY,
    Code              VARCHAR(30)       NOT NULL CONSTRAINT UQ_ExpenseCategories_Code UNIQUE,
    Name              NVARCHAR(100)     NOT NULL,
    Description       NVARCHAR(500)     NULL,
    IsAllowable       BIT               NOT NULL,
    SortOrder         TINYINT           NOT NULL
);

-- Mirrors the OtherIncomeType enum in TaxCalculator.Core
CREATE TABLE dbo.OtherIncomeTypes (
    OtherIncomeTypeId         TINYINT       NOT NULL CONSTRAINT PK_OtherIncomeTypes PRIMARY KEY,
    Code                      VARCHAR(30)   NOT NULL CONSTRAINT UQ_OtherIncomeTypes_Code UNIQUE,
    Name                      NVARCHAR(100) NOT NULL,
    IncomeClass               CHAR(3)       NOT NULL,
    AllowsTaxDeducted         BIT           NOT NULL,
    AllowsStudentLoanDeducted BIT           NOT NULL,
    CONSTRAINT CK_OtherIncomeTypes_Class CHECK (IncomeClass IN ('NSI', 'PRP', 'SAV', 'DIV'))
);

-- Mirrors the StudentLoanPlan enum in TaxCalculator.Core
CREATE TABLE dbo.StudentLoanPlans (
    StudentLoanPlanId TINYINT      NOT NULL CONSTRAINT PK_StudentLoanPlans PRIMARY KEY,
    Name              NVARCHAR(50) NOT NULL,
    IsPostgraduate    BIT          NOT NULL
);

CREATE TABLE dbo.StudentLoanThresholds (
    TaxYearId         SMALLINT      NOT NULL CONSTRAINT FK_StudentLoanThresholds_TaxYears REFERENCES dbo.TaxYears (TaxYearId),
    StudentLoanPlanId TINYINT       NOT NULL CONSTRAINT FK_StudentLoanThresholds_Plans REFERENCES dbo.StudentLoanPlans (StudentLoanPlanId),
    AnnualThreshold   DECIMAL(18,2) NOT NULL,
    Rate              DECIMAL(5,4)  NOT NULL,
    CONSTRAINT PK_StudentLoanThresholds PRIMARY KEY (TaxYearId, StudentLoanPlanId)
);

------------------------------------------------------------------
-- User data
------------------------------------------------------------------
CREATE TABLE dbo.UserStudentLoanPlans (
    UserId            INT     NOT NULL CONSTRAINT FK_UserStudentLoanPlans_Users REFERENCES dbo.Users (UserId) ON DELETE CASCADE,
    StudentLoanPlanId TINYINT NOT NULL CONSTRAINT FK_UserStudentLoanPlans_Plans REFERENCES dbo.StudentLoanPlans (StudentLoanPlanId),
    CONSTRAINT PK_UserStudentLoanPlans PRIMARY KEY (UserId, StudentLoanPlanId)
);

CREATE TABLE dbo.Clients (
    ClientId    INT IDENTITY(1,1)  NOT NULL CONSTRAINT PK_Clients PRIMARY KEY,
    UserId      INT                NOT NULL CONSTRAINT FK_Clients_Users REFERENCES dbo.Users (UserId),
    Name        NVARCHAR(200)      NOT NULL,
    Email       NVARCHAR(256)      NULL,
    CreatedAt   DATETIME2(0)       NOT NULL CONSTRAINT DF_Clients_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt   DATETIME2(0)       NULL,
    DeletedAt   DATETIME2(0)       NULL
);
CREATE UNIQUE INDEX UX_Clients_User_Name ON dbo.Clients (UserId, Name) WHERE DeletedAt IS NULL;

CREATE TABLE dbo.Invoices (
    InvoiceId       INT IDENTITY(1,1)  NOT NULL CONSTRAINT PK_Invoices PRIMARY KEY,
    UserId          INT                NOT NULL CONSTRAINT FK_Invoices_Users REFERENCES dbo.Users (UserId),
    ClientId        INT                NULL     CONSTRAINT FK_Invoices_Clients REFERENCES dbo.Clients (ClientId),
    InvoiceNumber   NVARCHAR(50)       NOT NULL,
    Description     NVARCHAR(500)      NULL,
    InvoiceDate     DATE               NOT NULL,
    DueDate         DATE               NULL,
    PaidDate        DATE               NULL,      -- cash basis: income belongs to the tax year it was paid in
    Amount          DECIMAL(18,2)      NOT NULL,  -- net of VAT
    VatAmount       DECIMAL(18,2)      NOT NULL CONSTRAINT DF_Invoices_VatAmount DEFAULT (0),
    CreatedAt       DATETIME2(0)       NOT NULL CONSTRAINT DF_Invoices_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt       DATETIME2(0)       NULL,
    DeletedAt       DATETIME2(0)       NULL,      -- soft delete: HMRC expects records to be kept for 5+ years
    CONSTRAINT CK_Invoices_Amount CHECK (Amount > 0 AND VatAmount >= 0)
);
CREATE UNIQUE INDEX UX_Invoices_User_Number   ON dbo.Invoices (UserId, InvoiceNumber) WHERE DeletedAt IS NULL;
CREATE INDEX IX_Invoices_User_InvoiceDate     ON dbo.Invoices (UserId, InvoiceDate) INCLUDE (Amount, PaidDate, ClientId) WHERE DeletedAt IS NULL;
CREATE INDEX IX_Invoices_User_PaidDate        ON dbo.Invoices (UserId, PaidDate)    INCLUDE (Amount)                    WHERE DeletedAt IS NULL;
CREATE INDEX IX_Invoices_User_Amount          ON dbo.Invoices (UserId, Amount DESC) INCLUDE (InvoiceDate)               WHERE DeletedAt IS NULL;

CREATE TABLE dbo.Expenses (
    ExpenseId          INT IDENTITY(1,1)  NOT NULL CONSTRAINT PK_Expenses PRIMARY KEY,
    UserId             INT                NOT NULL CONSTRAINT FK_Expenses_Users REFERENCES dbo.Users (UserId),
    ExpenseCategoryId  INT                NOT NULL CONSTRAINT FK_Expenses_Categories REFERENCES dbo.ExpenseCategories (ExpenseCategoryId),
    ExpenseDate        DATE               NOT NULL,
    Supplier           NVARCHAR(200)      NULL,
    Description        NVARCHAR(500)      NULL,
    Amount             DECIMAL(18,2)      NOT NULL,
    BusinessUsePercent DECIMAL(5,2)       NOT NULL CONSTRAINT DF_Expenses_BusinessUsePercent DEFAULT (100),
    AllowableAmount    AS CAST(Amount * BusinessUsePercent / 100 AS DECIMAL(18,2)) PERSISTED,
    CreatedAt          DATETIME2(0)       NOT NULL CONSTRAINT DF_Expenses_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt          DATETIME2(0)       NULL,
    DeletedAt          DATETIME2(0)       NULL,
    CONSTRAINT CK_Expenses_Amount CHECK (Amount > 0),
    CONSTRAINT CK_Expenses_BusinessUsePercent CHECK (BusinessUsePercent BETWEEN 0 AND 100)
);
CREATE INDEX IX_Expenses_User_Date   ON dbo.Expenses (UserId, ExpenseDate) INCLUDE (AllowableAmount, ExpenseCategoryId) WHERE DeletedAt IS NULL;
CREATE INDEX IX_Expenses_User_Amount ON dbo.Expenses (UserId, Amount DESC) INCLUDE (ExpenseDate)                        WHERE DeletedAt IS NULL;

CREATE TABLE dbo.OtherIncome (
    OtherIncomeId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OtherIncome PRIMARY KEY,
    UserId              INT           NOT NULL CONSTRAINT FK_OtherIncome_Users REFERENCES dbo.Users (UserId),
    TaxYearId           SMALLINT      NOT NULL CONSTRAINT FK_OtherIncome_TaxYears REFERENCES dbo.TaxYears (TaxYearId),
    OtherIncomeTypeId   TINYINT       NOT NULL CONSTRAINT FK_OtherIncome_Types REFERENCES dbo.OtherIncomeTypes (OtherIncomeTypeId),
    Description         NVARCHAR(200) NULL,
    GrossAmount         DECIMAL(18,2) NOT NULL,
    TaxDeducted         DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtherIncome_TaxDeducted DEFAULT (0),
    StudentLoanDeducted DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtherIncome_StudentLoanDeducted DEFAULT (0),
    CreatedAt           DATETIME2(0)  NOT NULL CONSTRAINT DF_OtherIncome_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt           DATETIME2(0)  NULL,
    DeletedAt           DATETIME2(0)  NULL,
    CONSTRAINT CK_OtherIncome_Amounts CHECK (GrossAmount >= 0 AND TaxDeducted >= 0 AND StudentLoanDeducted >= 0 AND TaxDeducted <= GrossAmount)
);
CREATE INDEX IX_OtherIncome_User_Year ON dbo.OtherIncome (UserId, TaxYearId) WHERE DeletedAt IS NULL;

CREATE TABLE dbo.PensionContributions (
    PensionContributionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PensionContributions PRIMARY KEY,
    UserId                INT           NOT NULL CONSTRAINT FK_PensionContributions_Users REFERENCES dbo.Users (UserId),
    TaxYearId             SMALLINT      NOT NULL CONSTRAINT FK_PensionContributions_TaxYears REFERENCES dbo.TaxYears (TaxYearId),
    ContributionType      CHAR(3)       NOT NULL CONSTRAINT DF_PensionContributions_Type DEFAULT ('RAS'),
    ProviderName          NVARCHAR(200) NULL,
    NetAmountPaid         DECIMAL(18,2) NOT NULL,
    CreatedAt             DATETIME2(0)  NOT NULL CONSTRAINT DF_PensionContributions_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt             DATETIME2(0)  NULL,
    DeletedAt             DATETIME2(0)  NULL,
    CONSTRAINT CK_PensionContributions_Amount CHECK (NetAmountPaid > 0),
    CONSTRAINT CK_PensionContributions_Type CHECK (ContributionType IN ('RAS'))  -- relief at source only for now
);
CREATE INDEX IX_PensionContributions_User_Year ON dbo.PensionContributions (UserId, TaxYearId) WHERE DeletedAt IS NULL;

------------------------------------------------------------------
-- Calculation snapshots (immutable once written)
------------------------------------------------------------------
CREATE TABLE dbo.TaxCalculations (
    TaxCalculationId            INT IDENTITY(1,1)  NOT NULL CONSTRAINT PK_TaxCalculations PRIMARY KEY,
    UserId                      INT                NOT NULL CONSTRAINT FK_TaxCalculations_Users REFERENCES dbo.Users (UserId),
    TaxYearId                   SMALLINT           NOT NULL CONSTRAINT FK_TaxCalculations_TaxYears REFERENCES dbo.TaxYears (TaxYearId),
    TaxRegion                   CHAR(3)            NOT NULL,
    AccountingBasis             CHAR(1)            NOT NULL CONSTRAINT DF_TaxCalculations_Basis DEFAULT ('C'),
    UsedTradingAllowance        BIT                NOT NULL,
    TradingIncome               DECIMAL(18,2)      NOT NULL,
    AllowableExpenses           DECIMAL(18,2)      NOT NULL,
    TradingProfit               DECIMAL(18,2)      NOT NULL,
    OtherNonSavingsIncome       DECIMAL(18,2)      NOT NULL,
    PropertyIncome              DECIMAL(18,2)      NOT NULL,
    SavingsIncome               DECIMAL(18,2)      NOT NULL,
    DividendIncome              DECIMAL(18,2)      NOT NULL,
    TotalIncome                 DECIMAL(18,2)      NOT NULL,
    PensionContributionsGross   DECIMAL(18,2)      NOT NULL,
    PersonalAllowance           DECIMAL(18,2)      NOT NULL,
    TaxableIncome               DECIMAL(18,2)      NOT NULL,
    IncomeTax                   DECIMAL(18,2)      NOT NULL,
    Class4NI                    DECIMAL(18,2)      NOT NULL,
    Class2NIVoluntary           DECIMAL(18,2)      NOT NULL,
    StudentLoanRepayment        DECIMAL(18,2)      NOT NULL,
    TotalLiability              DECIMAL(18,2)      NOT NULL,
    TaxDeductedAtSource         DECIMAL(18,2)      NOT NULL,
    StudentLoanDeductedAtSource DECIMAL(18,2)      NOT NULL,
    AmountDue                   DECIMAL(18,2)      NOT NULL,  -- negative = repayment due
    PaymentOnAccount            DECIMAL(18,2)      NOT NULL,  -- each of the two instalments; 0 if not required
    Warnings                    NVARCHAR(MAX)      NOT NULL CONSTRAINT DF_TaxCalculations_Warnings DEFAULT (N'[]'),
    CalculatedAt                DATETIME2(0)       NOT NULL CONSTRAINT DF_TaxCalculations_CalculatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT CK_TaxCalculations_Region CHECK (TaxRegion IN ('RUK', 'SCO')),
    CONSTRAINT CK_TaxCalculations_Basis CHECK (AccountingBasis IN ('C')),  -- cash only for now
    CONSTRAINT CK_TaxCalculations_Warnings CHECK (ISJSON(Warnings) = 1)
);
CREATE INDEX IX_TaxCalculations_User_Year ON dbo.TaxCalculations (UserId, TaxYearId, CalculatedAt DESC);

CREATE TABLE dbo.TaxCalculationLines (
    TaxCalculationLineId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TaxCalculationLines PRIMARY KEY,
    TaxCalculationId     INT               NOT NULL CONSTRAINT FK_TaxCalculationLines_Calculations REFERENCES dbo.TaxCalculations (TaxCalculationId) ON DELETE CASCADE,
    LineType             VARCHAR(20)       NOT NULL,
    BandName             NVARCHAR(50)      NOT NULL,
    AmountInBand         DECIMAL(18,2)     NOT NULL,
    Rate                 DECIMAL(5,4)      NOT NULL,
    Tax                  DECIMAL(18,2)     NOT NULL,
    SortOrder            SMALLINT          NOT NULL
);
CREATE INDEX IX_TaxCalculationLines_Calculation ON dbo.TaxCalculationLines (TaxCalculationId);
