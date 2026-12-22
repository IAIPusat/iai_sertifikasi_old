IF COL_LENGTH('dbo.ExamSchedule', 'IsBookingClosed') IS NULL
BEGIN
    ALTER TABLE dbo.ExamSchedule
    ADD IsBookingClosed bit NOT NULL
        CONSTRAINT DF_ExamSchedule_IsBookingClosed DEFAULT (0) WITH VALUES;
END;
GO