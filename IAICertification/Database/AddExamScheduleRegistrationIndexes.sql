-- Indexes for member schedule lookup and registration exclusion.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.ExamScheduleRegistration') AND name = 'IX_ExamScheduleRegistration_MemberId')
BEGIN
    CREATE NONCLUSTERED INDEX IX_ExamScheduleRegistration_MemberId
    ON dbo.ExamScheduleRegistration (MemberId) INCLUDE (Id);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.ExamScheduleRegistrationDetail') AND name = 'IX_ExamScheduleRegistrationDetail_Location_Registration')
BEGIN
    CREATE NONCLUSTERED INDEX IX_ExamScheduleRegistrationDetail_Location_Registration
    ON dbo.ExamScheduleRegistrationDetail (ExamScheduleLocationId, ExamScheduleRegistrationId);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.ExamSchedule') AND name = 'IX_ExamSchedule_ExamDate')
BEGIN
    CREATE NONCLUSTERED INDEX IX_ExamSchedule_ExamDate
    ON dbo.ExamSchedule (ExamDate) INCLUDE (CourseId, PeriodId, StartTime, EndTime);
END;
GO