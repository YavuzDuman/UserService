using System.ComponentModel.DataAnnotations;

namespace UserService.Entities.Dtos
{
	public class UserRegistrationDto
	{
		[Required]
		[EmailAddress]
		public string Email { get; set; }

		[Required]
		public string Password { get; set; }

		[Required]
		public string FirstName { get; set; }

		[Required]
		public string LastName { get; set; }
	}
}
