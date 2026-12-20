using System;

namespace IAICertification.ViewModels.Tutor
{
	public class DeviceTransferHistoryViewModel
	{
		public int Id { get; set; }
		public int LoginExamId { get; set; }
		public string MemberId { get; set; }
		public string Reason { get; set; }
		public string Status { get; set; }
		public DateTime RequestedAt { get; set; }
		public DateTime? ProcessedAt { get; set; }
		public string ProcessedBy { get; set; }
	}
}
