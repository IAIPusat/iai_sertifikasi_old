namespace IAICertification.Models
{

	public class Admin : User
	{
		public string Status { get; set; }

		public Application Application { get; set; }

		public Admin()
		{
			Status = "";
			Application = new Application();
		}
	}
}