using System;
using System.Collections.Generic;
using System.Linq;
using IAICertification.Models;
using IAICertification.ViewModels.Tutor;

namespace IAICertification.Repositories
{
	public class DeviceTransferHistoryRepository
	{
		private static DeviceTransferHistoryRepository instance;

		public static DeviceTransferHistoryRepository GetInstance()
		{
			return instance ?? (instance = new DeviceTransferHistoryRepository());
		}

		public int AddRequest(int loginExamId, string memberId, string reason, DateTime requestedAt)
		{
			return DatabaseRepository.GetInstance().Database.ExecuteSqlCommand(
				"INSERT INTO dbo.DeviceTransferHistory (LoginExamId, MemberId, Reason, Status, RequestedAt) VALUES (@p0, @p1, @p2, 'Pending', @p3)",
				loginExamId, memberId, reason, requestedAt);
		}

		public int RecordDetection(int loginExamId, string memberId, DateTime detectedAt)
		{
			return DatabaseRepository.GetInstance().Database.ExecuteSqlCommand(
				"INSERT INTO dbo.DeviceTransferHistory (LoginExamId, MemberId, Reason, Status, RequestedAt) VALUES (@p0, @p1, NULL, 'Detected', @p2)",
				loginExamId, memberId, detectedAt);
		}

		public int ResolveOpenForMember(string memberId, DateTime processedAt)
		{
			return DatabaseRepository.GetInstance().Database.ExecuteSqlCommand(@"
UPDATE dbo.DeviceTransferHistory
SET Status = CASE WHEN Status = 'Pending' THEN 'Rejected' ELSE 'Resolved' END,
    ProcessedAt = @p1
WHERE MemberId = @p0
  AND Status IN ('Detected', 'Pending')", memberId, processedAt);
		}

		public int CompleteRequest(int loginExamId, string memberId, string reason, string status, DateTime requestedAt, DateTime processedAt, string processedBy)
		{
			return DatabaseRepository.GetInstance().Database.ExecuteSqlCommand(@"
UPDATE dbo.DeviceTransferHistory
SET Status = @p3, ProcessedAt = @p5, ProcessedBy = @p6
WHERE LoginExamId = @p0 AND MemberId = @p1 AND Status = 'Pending';

IF @@ROWCOUNT = 0
    INSERT INTO dbo.DeviceTransferHistory (LoginExamId, MemberId, Reason, Status, RequestedAt, ProcessedAt, ProcessedBy)
    VALUES (@p0, @p1, @p2, @p3, @p4, @p5, @p6);

IF @p3 = 'Approved'
    UPDATE dbo.DeviceTransferHistory
    SET Status = 'Resolved', ProcessedAt = @p5, ProcessedBy = @p6
    WHERE MemberId = @p1
      AND Status = 'Detected'
      AND RequestedAt <= @p5;",
				loginExamId, memberId, reason, status, requestedAt, processedAt, processedBy);
		}

		public int RejectOtherPendingRequests(string memberId, int keepLoginExamId, DateTime processedAt, string processedBy)
		{
			return DatabaseRepository.GetInstance().Database.ExecuteSqlCommand(@"
UPDATE dbo.DeviceTransferHistory
SET Status = 'Rejected', ProcessedAt = @p2, ProcessedBy = @p3
WHERE MemberId = @p0 AND Status = 'Pending' AND LoginExamId <> @p1",
				memberId, keepLoginExamId, processedAt, processedBy);
		}

		public List<DeviceTransferHistoryViewModel> GetRecent(int count)
		{
			return DatabaseRepository.GetInstance().Database.SqlQuery<DeviceTransferHistoryViewModel>(@"
SELECT TOP (@p0) history.Id, history.LoginExamId, history.MemberId, history.Reason,
       CASE WHEN history.Status = 'Detected' AND EXISTS (
           SELECT 1
           FROM dbo.DeviceTransferHistory AS decision
           WHERE decision.MemberId = history.MemberId
             AND decision.Status = 'Approved'
             AND decision.ProcessedAt >= history.RequestedAt
       ) THEN 'Resolved' ELSE history.Status END AS Status,
       history.RequestedAt, history.ProcessedAt, history.ProcessedBy
FROM dbo.DeviceTransferHistory AS history
ORDER BY history.RequestedAt DESC, history.Id DESC", count).ToList();
		}

		public DeviceTransferHistoryViewModel GetHistory(int id)
		{
			return DatabaseRepository.GetInstance().Database.SqlQuery<DeviceTransferHistoryViewModel>(@"
SELECT Id, LoginExamId, MemberId, Reason, Status, RequestedAt, ProcessedAt, ProcessedBy
FROM dbo.DeviceTransferHistory
WHERE Id = @p0", id).FirstOrDefault();
		}

		public int DeleteHistory(int id)
		{
			return DatabaseRepository.GetInstance().Database.ExecuteSqlCommand(
				"DELETE FROM dbo.DeviceTransferHistory WHERE Id = @p0", id);
		}

		public List<DeviceTransferHistoryViewModel> GetRecentDetections(DateTime since, int count)
		{
			return DatabaseRepository.GetInstance().Database.SqlQuery<DeviceTransferHistoryViewModel>(@"
SELECT TOP (@p0) Id, LoginExamId, MemberId, Reason, Status, RequestedAt, ProcessedAt, ProcessedBy
FROM dbo.DeviceTransferHistory
WHERE Status = 'Detected' AND RequestedAt >= @p1
ORDER BY RequestedAt DESC, Id DESC", count, since).ToList();
		}

		public long GetLatestDetectionId()
		{
			return DatabaseRepository.GetInstance().Database.SqlQuery<long>(
				"SELECT ISNULL(MAX(Id), 0) FROM dbo.DeviceTransferHistory WHERE Status = 'Detected'").FirstOrDefault();
		}

		public List<DeviceTransferHistoryViewModel> GetDetectionsAfter(long afterId, DateTime since, int count)
		{
			return DatabaseRepository.GetInstance().Database.SqlQuery<DeviceTransferHistoryViewModel>(@"
SELECT TOP (@p0) Id, LoginExamId, MemberId, Reason, Status, RequestedAt, ProcessedAt, ProcessedBy
FROM dbo.DeviceTransferHistory
WHERE Status = 'Detected' AND Id > @p1 AND RequestedAt >= @p2
ORDER BY Id ASC", count, afterId, since).ToList();
		}

		public DeviceTransferHistoryViewModel GetLatestMemberDetection(int loginExamId, string memberId, DateTime since)
		{
			return DatabaseRepository.GetInstance().Database.SqlQuery<DeviceTransferHistoryViewModel>(@"
SELECT TOP (1) Id, LoginExamId, MemberId, Reason, Status, RequestedAt, ProcessedAt, ProcessedBy
FROM dbo.DeviceTransferHistory AS detection
WHERE detection.Status = 'Detected'
  AND detection.LoginExamId = @p0
  AND detection.MemberId = @p1
  AND detection.RequestedAt >= @p2
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.DeviceTransferHistory AS decision
      WHERE decision.MemberId = detection.MemberId
        AND decision.Status IN ('Approved', 'Resolved')
        AND (decision.Status = 'Resolved' OR decision.ProcessedAt >= detection.RequestedAt)
  )
ORDER BY detection.Id DESC", loginExamId, memberId, since).FirstOrDefault();
		}

		public string GetLatestRequestStatus(int loginExamId, string memberId)
		{
			return DatabaseRepository.GetInstance().Database.SqlQuery<string>(@"
SELECT TOP (1) Status
FROM dbo.DeviceTransferHistory
WHERE LoginExamId = @p0
  AND MemberId = @p1
  AND Status IN ('Pending', 'Approved', 'Rejected')
ORDER BY Id DESC", loginExamId, memberId).FirstOrDefault();
		}
	}
}
