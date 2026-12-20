namespace IAICertification.ViewModels.User
{

	public class ChangePasswordPostViewModel
	{
		public string OldPassword { get; set; }

		public string NewPassword { get; set; }

		public string ConfirmNewPassword { get; set; }
	}
}