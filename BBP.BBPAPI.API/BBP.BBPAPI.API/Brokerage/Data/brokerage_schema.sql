-- Brokerage schema in the bbp database (SQL Server): Quant product tables, kept apart from core BBP tables
-- and broker-neutral, so a move from TastyTrade to another provider doesn't touch them.
--
-- BBP.CORE.API applies this itself (Brokerage/Data/BrokerageDb.cs, BrokerageDb.Statements) the first time a
-- watchlist is used. Every statement only creates what is missing, so running it again is harmless.
-- This file is the same SQL for reading or running by hand; keep the two in step.

IF SCHEMA_ID(N'brokerage') IS NULL EXEC(N'CREATE SCHEMA brokerage');
GO

-- A user's named watchlists. UserId is the BBP user id (as in Notification.userid).
IF OBJECT_ID(N'brokerage.Watchlist', N'U') IS NULL
CREATE TABLE brokerage.Watchlist (
    Id          uniqueidentifier NOT NULL CONSTRAINT PK_brokerage_Watchlist PRIMARY KEY DEFAULT NEWID(),
    UserId      nvarchar(100)    NOT NULL,
    Name        nvarchar(60)     NOT NULL,
    SortOrder   int              NOT NULL DEFAULT 0,
    Added       datetime2        NOT NULL DEFAULT SYSUTCDATETIME(),
    Updated     datetime2        NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_brokerage_Watchlist_User_Name UNIQUE (UserId, Name)   -- also the index for lookups by user
);
GO

-- The symbols in each list, in display order. Deleting a list deletes its symbols.
IF OBJECT_ID(N'brokerage.WatchlistSymbol', N'U') IS NULL
CREATE TABLE brokerage.WatchlistSymbol (
    WatchlistId uniqueidentifier NOT NULL
        CONSTRAINT FK_brokerage_WatchlistSymbol_Watchlist REFERENCES brokerage.Watchlist (Id) ON DELETE CASCADE,
    Symbol      nvarchar(32)     NOT NULL,
    SortOrder   int              NOT NULL DEFAULT 0,
    Added       datetime2        NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_brokerage_WatchlistSymbol PRIMARY KEY (WatchlistId, Symbol)
);
GO

-- Analyzer positions: a user's simulated orders per underlying (1-4 legs each).
-- Orders with an expired leg are deleted by the API when the list is next read.
IF OBJECT_ID(N'brokerage.AnalysisOrder', N'U') IS NULL
CREATE TABLE brokerage.AnalysisOrder (
    Id          uniqueidentifier NOT NULL CONSTRAINT PK_brokerage_AnalysisOrder PRIMARY KEY DEFAULT NEWID(),
    UserId      nvarchar(100)    NOT NULL,
    Underlying  nvarchar(32)     NOT NULL,
    Source      nvarchar(10)     NOT NULL DEFAULT N'SIM',   -- SIM (simulated) or ACTUAL
    Included    bit              NOT NULL DEFAULT 1,        -- counted in the P&L chart
    SortOrder   int              NOT NULL DEFAULT 0,
    Added       datetime2        NOT NULL DEFAULT SYSUTCDATETIME(),
    Updated     datetime2        NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_brokerage_AnalysisOrder_User_Underlying')
CREATE INDEX IX_brokerage_AnalysisOrder_User_Underlying ON brokerage.AnalysisOrder (UserId, Underlying);
GO

-- The legs of each order. Deleting an order deletes its legs.
IF OBJECT_ID(N'brokerage.AnalysisLeg', N'U') IS NULL
CREATE TABLE brokerage.AnalysisLeg (
    OrderId        uniqueidentifier NOT NULL
        CONSTRAINT FK_brokerage_AnalysisLeg_Order REFERENCES brokerage.AnalysisOrder (Id) ON DELETE CASCADE,
    LegNo          int              NOT NULL,
    Side           nvarchar(4)      NOT NULL,   -- BUY / SELL
    Quantity       int              NOT NULL,   -- positive
    Root           nvarchar(32)     NOT NULL,   -- e.g. SPXW
    Expiration     date             NOT NULL,
    SettlementType nvarchar(10)     NOT NULL DEFAULT N'',
    Strike         decimal(18,4)    NOT NULL,
    OptionType     nvarchar(4)      NOT NULL,   -- CALL / PUT
    Symbol         nvarchar(64)     NOT NULL,   -- broker (OCC) symbol
    StreamerSymbol nvarchar(64)     NOT NULL,   -- quote symbol
    Multiplier     int              NOT NULL DEFAULT 100,
    CONSTRAINT PK_brokerage_AnalysisLeg PRIMARY KEY (OrderId, LegNo)
);
GO

-- Real orders sent to (or found at) the broker. One row per trade: Id stays the same across replacements while
-- BrokerOrderId follows the order working now. Algo / AlgoParams are reserved for working a trade automatically.
IF OBJECT_ID(N'brokerage.WorkingOrder', N'U') IS NULL
CREATE TABLE brokerage.WorkingOrder (
    Id             uniqueidentifier NOT NULL CONSTRAINT PK_brokerage_WorkingOrder PRIMARY KEY,
    UserId         nvarchar(100)    NOT NULL,
    Account        nvarchar(40)     NOT NULL,
    BrokerOrderId  nvarchar(40)     NOT NULL DEFAULT N'',
    Underlying     nvarchar(32)     NOT NULL,
    SpreadName     nvarchar(40)     NOT NULL DEFAULT N'',
    Quantity       int              NOT NULL,
    LimitPrice     decimal(18,4)    NOT NULL,
    PriceEffect    nvarchar(10)     NOT NULL,   -- DEBIT / CREDIT
    TimeInForce    nvarchar(10)     NOT NULL DEFAULT N'DAY',
    Status         nvarchar(30)     NOT NULL DEFAULT N'',
    Working        bit              NOT NULL DEFAULT 1,
    FilledQuantity int              NOT NULL DEFAULT 0,
    ReplaceCount   int              NOT NULL DEFAULT 0,
    Source         nvarchar(10)     NOT NULL DEFAULT N'QUANT',   -- QUANT (sent from Quant) or BROKER (found there)
    Message        nvarchar(500)    NOT NULL DEFAULT N'',
    LegsJson       nvarchar(max)    NOT NULL,
    Algo           nvarchar(30)     NULL,
    AlgoParams     nvarchar(1000)   NULL,
    Placed         datetime2        NOT NULL DEFAULT SYSUTCDATETIME(),
    Updated        datetime2        NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_brokerage_WorkingOrder_User')
CREATE INDEX IX_brokerage_WorkingOrder_User ON brokerage.WorkingOrder (UserId, Working, Updated);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_brokerage_WorkingOrder_Broker')
CREATE INDEX IX_brokerage_WorkingOrder_Broker ON brokerage.WorkingOrder (Account, BrokerOrderId);
GO

-- Every action on a trade: PLACE, REPLACE, CANCEL, STATUS (a change seen at the broker), ADOPT, ERROR.
IF OBJECT_ID(N'brokerage.WorkingOrderEvent', N'U') IS NULL
CREATE TABLE brokerage.WorkingOrderEvent (
    EventId        bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_brokerage_WorkingOrderEvent PRIMARY KEY,
    OrderId        uniqueidentifier NOT NULL
        CONSTRAINT FK_brokerage_WorkingOrderEvent_Order REFERENCES brokerage.WorkingOrder (Id) ON DELETE CASCADE,
    At             datetime2        NOT NULL DEFAULT SYSUTCDATETIME(),
    Action         nvarchar(20)     NOT NULL,
    BrokerOrderId  nvarchar(40)     NOT NULL DEFAULT N'',
    Price          decimal(18,4)    NULL,
    Status         nvarchar(30)     NOT NULL DEFAULT N'',
    Message        nvarchar(500)    NOT NULL DEFAULT N''
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_brokerage_WorkingOrderEvent_Order')
CREATE INDEX IX_brokerage_WorkingOrderEvent_Order ON brokerage.WorkingOrderEvent (OrderId, At);
GO

-- Per-user Quant settings, one row per setting (Home tab gear), e.g. OrderMaxCapPercent, OrderStepPercent.
IF OBJECT_ID(N'brokerage.UserSetting', N'U') IS NULL
CREATE TABLE brokerage.UserSetting (
    UserId      nvarchar(100)    NOT NULL,
    Name        nvarchar(60)     NOT NULL,
    Value       nvarchar(400)    NOT NULL,
    Updated     datetime2        NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_brokerage_UserSetting PRIMARY KEY (UserId, Name)
);
GO
