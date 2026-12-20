IF COL_LENGTH('dbo.LoginExam', 'TransferReason') IS NULL
BEGIN
    ALTER TABLE dbo.LoginExam ADD TransferReason varchar(500) NULL;
END;
GO

IF COL_LENGTH('dbo.LoginExam', 'TransferSessionToken') IS NULL
BEGIN
    ALTER TABLE dbo.LoginExam ADD TransferSessionToken varchar(255) NULL;
END;
GO
