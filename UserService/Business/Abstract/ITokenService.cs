using UserService.Entities;

namespace UserService.Business.Abstract
{
	public interface ITokenService
	{
		string CreateToken(AppUser user);
	}
}
