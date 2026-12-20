using System;

namespace IAICertification.ViewModels.Tutor
{
	public class DeviceTransferViewModel
	{
		public int LoginExamId { get; set; }
		public string MemberId { get; set; }
		public DateTime RequestedAt { get; set; }
		public string Reason { get; set; }
	}
}
