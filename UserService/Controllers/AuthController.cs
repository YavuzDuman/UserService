using Microsoft.AspNetCore.Identity;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using System.Security.Claims;
using UserService.Entities;
using UserService.Business.Abstract;
using UserService.Entities.Dtos; // ITokenService için Abstract klasörü

// Namespace'i Controller'ların bulunduğu klasöre göre düzenleyin
namespace UserService.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class AuthController : ControllerBase
	{
		private readonly SignInManager<AppUser> _signInManager;
		private readonly UserManager<AppUser> _userManager;
		private readonly ILogger<AuthController> _logger;
		private readonly ITokenService _tokenService; 

		public AuthController(
			SignInManager<AppUser> signInManager,
			UserManager<AppUser> userManager,
			ILogger<AuthController> logger,
			ITokenService tokenService) 
		{
			_signInManager = signInManager;
			_userManager = userManager;
			_logger = logger;
			_tokenService = tokenService;
		}

		[HttpPost("login")]
		public async Task<IActionResult> Login([FromBody] UserLoginDto loginDto)
		{
			if(!ModelState.IsValid)
			{
				return BadRequest(ModelState);
			}

			var user = await _userManager.FindByEmailAsync(loginDto.Email);

			if (user == null)
			{
				return Unauthorized(new { Message = "Kullanıcı adı veya şifre hatalı." });
			}

			var result = await _signInManager.CheckPasswordSignInAsync(user, loginDto.Password, lockoutOnFailure: true);
			
			if(result.Succeeded)
			{
				var token = _tokenService.CreateToken(user);
				_logger.LogInformation($"Yerel kullanıcı başarılı giriş yaptı: {user.Email}");

				return Ok(new
				{
					Token = token,
					UserId = user.Id,
					Email = user.Email
				});

			}

			if (result.IsLockedOut)
			{
				return Unauthorized(new { Message = "Hesabınız kilitlenmiştir. Daha sonra deneyin." });
			}

			return Unauthorized(new { Message = "Kullanıcı adı veya şifre hatalı." });
		}

		[HttpPost("register")]
		public async Task<IActionResult> Register([FromBody] UserRegistrationDto registerDto)
		{
			if (!ModelState.IsValid) return BadRequest(ModelState);

			var userExists = await _userManager.FindByEmailAsync(registerDto.Email);
			if (userExists != null) return Conflict(new { Message = "Bu e-posta adresi zaten kullanımda." });

			var newUser = new AppUser
			{
				Email = registerDto.Email,
				UserName = registerDto.Email,
				FirstName = registerDto.FirstName,
				LastName = registerDto.LastName,
				EmailConfirmed = false
			};

			var result = await _userManager.CreateAsync(newUser, registerDto.Password);

			if (result.Succeeded)
			{
				_logger.LogInformation($"Yeni yerel kullanıcı kaydedildi: {newUser.Email}");
				return Ok(new { Message = "Kullanıcı kaydı başarılı. Lütfen giriş yapın." });
			}

			return BadRequest(result.Errors);
		}


		[HttpGet("google-login")]
		public IActionResult GoogleLogin()
		{
			var redirectUrl = Url.Action(nameof(ExternalLoginCallback), "Auth", new { returnUrl = "/" });

			var properties = _signInManager.ConfigureExternalAuthenticationProperties("Google", redirectUrl);

			return Challenge(properties, "Google");
		}

		[HttpGet("external-callback")]
		public async Task<IActionResult> ExternalLoginCallback(string returnUrl = null, string remoteError = null)
		{
			if (remoteError != null)
			{
				_logger.LogError($"Google giriş hatası: {remoteError}");
				return BadRequest(new { Message = "Google giriş hatası: " + remoteError });
			}

			var info = await _signInManager.GetExternalLoginInfoAsync();
			if (info == null)
			{
				_logger.LogError("Google giriş bilgisi alınamadı.");
				return Unauthorized(new { Message = "Giriş bilgisi alınamadı." });
			}

			var result = await _signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: true);

			AppUser user;

			if (result.Succeeded)
			{
				user = await _userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
				_logger.LogInformation($"Kullanıcı {user.Email} ile başarılı giriş yaptı.");
			}
			else if (result.IsLockedOut)
			{
				return Unauthorized(new { Message = "Hesap kilitli." });
			}
			else 
			{
				var email = info.Principal.FindFirst(ClaimTypes.Email)?.Value;

				if (email == null)
				{
					return BadRequest(new { Message = "Google'dan e-posta bilgisi alınamadı." });
				}

				user = new AppUser
				{
					UserName = email,
					Email = email,
					EmailConfirmed = true,
					FirstName = info.Principal.FindFirst(ClaimTypes.GivenName)?.Value ?? "",
					LastName = info.Principal.FindFirst(ClaimTypes.Surname)?.Value ?? "",
					ExternalProvider = info.LoginProvider
				};

				var createResult = await _userManager.CreateAsync(user);
				if (createResult.Succeeded)
				{
					createResult = await _userManager.AddLoginAsync(user, info);
					if (!createResult.Succeeded)
					{ 
						return BadRequest(new { Message = "Harici sağlayıcı login bilgisi eklenemedi." });
					}
					_logger.LogInformation($"Yeni kullanıcı {user.Email} kaydedildi.");
				}
				else
				{
					return BadRequest(new { Message = "Kullanıcı kaydı oluşturulamadı." });
				}
			}

			if (user != null)
			{
				var token = _tokenService.CreateToken(user); 

				return Ok(new { Token = token, UserId = user.Id, Email = user.Email });
			}

			return BadRequest(new { Message = "Bilinmeyen bir hata oluştu." });
		}

		[Authorize]
		[HttpGet("test-auth")]
		public IActionResult TestAuthorization()
		{
			var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "Bilinmiyor";
			var userEmail = User.FindFirst(ClaimTypes.Email)?.Value ?? "Bilinmiyor";

			return Ok(new
			{
				Message = "Başarılı! Bu uç noktaya sadece yetkili kullanıcılar erişebilir.",
				AuthenticatedUserId = userId,
				AuthenticatedUserEmail = userEmail
			});
		}
	}
}