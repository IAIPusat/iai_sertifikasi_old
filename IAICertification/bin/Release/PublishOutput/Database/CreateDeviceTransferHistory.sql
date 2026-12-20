IF OBJECT_ID('dbo.DeviceTransferHistory', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.DeviceTransferHistory
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_DeviceTransferHistory PRIMARY KEY,
        LoginExamId int NOT NULL,
        MemberId varchar(255) NOT NULL,
        Reason varchar(500) NULL,
        Status varchar(20) NOT NULL,
        RequestedAt datetime NOT NULL,
        ProcessedAt datetime NULL,
        ProcessedBy varchar(255) NULL
    );

    CREATE INDEX IX_DeviceTransferHistory_Status_RequestedAt
        ON dbo.DeviceTransferHistory (Status, RequestedAt DESC);

    CREATE INDEX IX_DeviceTransferHistory_LoginExamId_Id
        ON dbo.DeviceTransferHistory (LoginExamId, Id DESC);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_DeviceTransferHistory_Member_Status_RequestedAt' AND object_id = OBJECT_ID('dbo.DeviceTransferHistory'))
BEGIN
    CREATE INDEX IX_DeviceTransferHistory_Member_Status_RequestedAt
        ON dbo.DeviceTransferHistory (MemberId, Status, RequestedAt DESC, Id DESC);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_DeviceTransferHistory_Status_Id' AND object_id = OBJECT_ID('dbo.DeviceTransferHistory'))
BEGIN
    CREATE INDEX IX_DeviceTransferHistory_Status_Id
        ON dbo.DeviceTransferHistory (Status, Id);
END;
GO
