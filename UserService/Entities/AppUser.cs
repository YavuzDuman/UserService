using Microsoft.AspNetCore.Identity;

namespace UserService.Entities
{
	public class AppUser : IdentityUser
	{
		public string? FirstName { get; set; }
		public string? LastName { get; set; }
		public DateTime? BirthDate { get; set; }

		public string? ExternalProvider { get; set; }
	}
}
