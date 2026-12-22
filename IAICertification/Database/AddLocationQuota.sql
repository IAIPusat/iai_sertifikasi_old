IF OBJECT_ID(N'dbo.Location', N'U') IS NULL
    THROW 50001, 'Table dbo.Location not found in the current database.', 1;

IF COL_LENGTH('dbo.Location', 'Quota') IS NULL
BEGIN
    EXEC(N'ALTER TABLE dbo.Location ADD Quota int NULL;');
END;

IF OBJECT_ID('dbo.CK_Location_Quota', 'C') IS NULL
BEGIN
    EXEC(N'ALTER TABLE dbo.Location ADD CONSTRAINT CK_Location_Quota CHECK (Quota >= 0);');
END;
