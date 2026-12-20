using System.Collections.Generic;

namespace IAICertification.ViewModels.Tutor
{
	public class DeviceTransfersViewModel
	{
		public List<DeviceTransferViewModel> PendingRequests { get; set; }
		public List<DeviceTransferHistoryViewModel> History { get; set; }
		public List<DeviceTransferHistoryViewModel> DetectedLogins { get; set; }
	}
}
