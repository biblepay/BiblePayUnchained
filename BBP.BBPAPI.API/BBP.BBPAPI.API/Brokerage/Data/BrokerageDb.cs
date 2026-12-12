using BBPAPI;
using System.Data.SqlClient;

namespace BBP.CORE.API.Brokerage.Data
{
    // Creates the brokerage schema and its tables in the bbp database the first time they are needed.
    // Same SQL as brokerage_schema.sql (keep the two in step); each statement only creates what is missing.
    public static class BrokerageDb
    {
        public static readonly string[] Statements =
        {
            "IF SCHEMA_ID(N'brokerage') IS NULL EXEC(N'CREATE SCHEMA brokerage');",

            @"IF OBJECT_ID(N'brokerage.Watchlist', N'U') IS NULL
CREATE TABLE brokerage.Watchlist (
    Id          uniqueidentifier NOT NULL CONSTRAINT PK_brokerage_Watchlist PRIMARY KEY DEFAULT NEWID(),
    UserId      nvarchar(100)    NOT NULL,
    Name        nvarchar(60)     NOT NULL,
    SortOrder   int              NOT NULL DEFAULT 0,
    Added       datetime2        NOT NULL DEFAULT SYSUTCDATETIME(),
    Updated     datetime2        NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_brokerage_Watchlist_User_Name UNIQUE (UserId, Name)
);",

            @"IF OBJECT_ID(N'brokerage.WatchlistSymbol', N'U') IS NULL
CREATE TABLE brokerage.WatchlistSymbol (
    WatchlistId uniqueidentifier NOT NULL
        CONSTRAINT FK_brokerage_WatchlistSymbol_Watchlist REFERENCES brokerage.Watchlist (Id) ON DELETE CASCADE,
    Symbol      nvarchar(32)     NOT NULL,
    SortOrder   int              NOT NULL DEFAULT 0,
    Added       datetime2        NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_brokerage_WatchlistSymbol PRIMARY KEY (WatchlistId, Symbol)
);",

            // Analyzer positions: one row per order (1-4 legs), per user and underlying.
            @"IF OBJECT_ID(N'brokerage.AnalysisOrder', N'U') IS NULL
CREATE TABLE brokerage.AnalysisOrder (
    Id          uniqueidentifier NOT NULL CONSTRAINT PK_brokerage_AnalysisOrder PRIMARY KEY DEFAULT NEWID(),
    UserId      nvarchar(100)    NOT NULL,
    Underlying  nvarchar(32)     NOT NULL,
    Source      nvarchar(10)     NOT NULL DEFAULT N'SIM',
    Included    bit              NOT NULL DEFAULT 1,
    SortOrder   int              NOT NULL DEFAULT 0,
    Added       datetime2        NOT NULL DEFAULT SYSUTCDATETIME(),
    Updated     datetime2        NOT NULL DEFAULT SYSUTCDATETIME()
);",

            @"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_brokerage_AnalysisOrder_User_Underlying')
CREATE INDEX IX_brokerage_AnalysisOrder_User_Underlying ON brokerage.AnalysisOrder (UserId, Underlying);",

            @"IF OBJECT_ID(N'brokerage.AnalysisLeg', N'U') IS NULL
CREATE TABLE brokerage.AnalysisLeg (
    OrderId        uniqueidentifier NOT NULL
        CONSTRAINT FK_brokerage_AnalysisLeg_Order REFERENCES brokerage.AnalysisOrder (Id) ON DELETE CASCADE,
    LegNo          int              NOT NULL,
    Side           nvarchar(4)      NOT NULL,
    Quantity       int              NOT NULL,
    Root           nvarchar(32)     NOT NULL,
    Expiration     date             NOT NULL,
    SettlementType nvarchar(10)     NOT NULL DEFAULT N'',
    Strike         decimal(18,4)    NOT NULL,
    OptionType     nvarchar(4)      NOT NULL,
    Symbol         nvarchar(64)     NOT NULL,
    StreamerSymbol nvarchar(64)     NOT NULL,
    Multiplier     int              NOT NULL DEFAULT 100,
    CONSTRAINT PK_brokerage_AnalysisLeg PRIMARY KEY (OrderId, LegNo)
);",

            // Real orders: one row per trade (Id stays the same across replacements), plus its history.
            @"IF OBJECT_ID(N'brokerage.WorkingOrder', N'U') IS NULL
CREATE TABLE brokerage.WorkingOrder (
    Id             uniqueidentifier NOT NULL CONSTRAINT PK_brokerage_WorkingOrder PRIMARY KEY,
    UserId         nvarchar(100)    NOT NULL,
    Account        nvarchar(40)     NOT NULL,
    BrokerOrderId  nvarchar(40)     NOT NULL DEFAULT N'',
    Underlying     nvarchar(32)     NOT NULL,
    SpreadName     nvarchar(40)     NOT NULL DEFAULT N'',
    Quantity       int              NOT NULL,
    LimitPrice     decimal(18,4)    NOT NULL,
    PriceEffect    nvarchar(10)     NOT NULL,
    TimeInForce    nvarchar(10)     NOT NULL DEFAULT N'DAY',
    Status         nvarchar(30)     NOT NULL DEFAULT N'',
    Working        bit              NOT NULL DEFAULT 1,
    FilledQuantity int              NOT NULL DEFAULT 0,
    ReplaceCount   int              NOT NULL DEFAULT 0,
    Source         nvarchar(10)     NOT NULL DEFAULT N'QUANT',
    Message        nvarchar(500)    NOT NULL DEFAULT N'',
    LegsJson       nvarchar(max)    NOT NULL,
    Algo           nvarchar(30)     NULL,
    AlgoParams     nvarchar(1000)   NULL,
    Placed         datetime2        NOT NULL DEFAULT SYSUTCDATETIME(),
    Updated        datetime2        NOT NULL DEFAULT SYSUTCDATETIME()
);",

            @"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_brokerage_WorkingOrder_User')
CREATE INDEX IX_brokerage_WorkingOrder_User ON brokerage.WorkingOrder (UserId, Working, Updated);",

            @"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_brokerage_WorkingOrder_Broker')
CREATE INDEX IX_brokerage_WorkingOrder_Broker ON brokerage.WorkingOrder (Account, BrokerOrderId);",

            @"IF OBJECT_ID(N'brokerage.WorkingOrderEvent', N'U') IS NULL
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
);",

            @"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_brokerage_WorkingOrderEvent_Order')
CREATE INDEX IX_brokerage_WorkingOrderEvent_Order ON brokerage.WorkingOrderEvent (OrderId, At);",

            // Per-user Quant settings, one row per setting (Home tab gear).
            @"IF OBJECT_ID(N'brokerage.UserSetting', N'U') IS NULL
CREATE TABLE brokerage.UserSetting (
    UserId      nvarchar(100)    NOT NULL,
    Name        nvarchar(60)     NOT NULL,
    Value       nvarchar(4000)   NOT NULL,
    Updated     datetime2        NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_brokerage_UserSetting PRIMARY KEY (UserId, Name)
);",

            // Scan settings (one JSON value) outgrew 400 characters with the CANSLIM fields.
            @"IF COL_LENGTH(N'brokerage.UserSetting', N'Value') < 8000
ALTER TABLE brokerage.UserSetting ALTER COLUMN Value nvarchar(4000) NOT NULL;",

            // Get Me Out (Close Entire Position) runs: the trades each run sent and their mid when sent, so the fill
            // cost report covers exactly those (never another order in the same symbol). FillPrice once filled.
            @"IF OBJECT_ID(N'brokerage.CloseBatch', N'U') IS NULL
CREATE TABLE brokerage.CloseBatch (
    BatchId        uniqueidentifier NOT NULL,
    OrderId        uniqueidentifier NOT NULL,
    UserId         nvarchar(100)    NOT NULL,
    Underlying     nvarchar(32)     NOT NULL,
    Seq            int              NOT NULL,
    MidAtSend      decimal(18,4)    NOT NULL,
    NaturalAtSend  decimal(18,4)    NULL,
    Multiplier     int              NOT NULL DEFAULT 100,
    FillPrice      decimal(18,4)    NULL,
    Created        datetime2        NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_brokerage_CloseBatch PRIMARY KEY (BatchId, OrderId)
);",

            @"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_brokerage_CloseBatch_User')
CREATE INDEX IX_brokerage_CloseBatch_User ON brokerage.CloseBatch (UserId, Created);",
        };

        private static readonly object _lock = new();
        private static bool _ready;

        // Throws (and retries on the next call) if the schema can't be created, e.g. missing permissions.
        public static void EnsureSchema()
        {
            if (_ready) return;
            lock (_lock)
            {
                if (_ready) return;
                foreach (string sql in Statements)
                {
                    try
                    {
                        SQLDatabase0.ExecuteNonQueryThrowError(new SqlCommand(sql), "");
                    }
                    catch (Exception ex)
                    {
                        BMSCommon.Common.Log("BrokerageDb.EnsureSchema failed: " + ex.Message);
                        throw new Exception("Could not set up the brokerage tables: " + ex.Message, ex);
                    }
                }
                BMSCommon.Common.Log("BrokerageDb: brokerage schema is ready.");
                _ready = true;
            }
        }
    }
}
