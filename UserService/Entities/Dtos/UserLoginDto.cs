using System.ComponentModel.DataAnnotations;

namespace UserService.Entities.Dtos
{
	public class UserLoginDto
	{
		[Required]
		[EmailAddress]
		public string Email { get; set; }

		[Required]
		public string Password { get; set; }
	}
}
