using System.ComponentModel.DataAnnotations;

namespace IAICertification.ViewModels.Auth
{ 
public class LoginPostViewModel
{
	[Required]
	public string Email { get; set; }

	[Required]
	public string Password { get; set; }
}
}
