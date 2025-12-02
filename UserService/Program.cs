using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using UserService.DataAccess.Context;
using UserService.Entities;           
using Microsoft.AspNetCore.Authentication;
using UserService.Business.Abstract;
using UserService.Business.Concrete;
using Microsoft.AspNetCore.Authentication.JwtBearer; 
using Microsoft.IdentityModel.Tokens;               
using System.Text;                                  

var builder = WebApplication.CreateBuilder(args);

// ====================================================================
// 1. VERÝTABANI VE IDENTITY YAPILANDIRMASI
// ====================================================================

builder.Services.AddDbContext<AppDbContext>(options =>
{
	options.UseNpgsql(builder.Configuration.GetConnectionString("PostgreSqlConnection"));
});

builder.Services.AddIdentity<AppUser, IdentityRole>()
	.AddEntityFrameworkStores<AppDbContext>()
	.AddDefaultTokenProviders();

// ====================================================================
// 2. AUTHENTICATION SCHEME'LERÝ VE SAÐLAYICILARI (Google + JWT)
// ====================================================================

// appsettings.json dosyasýndan JWT ayarlarýný çekme
var key = builder.Configuration["JwtSettings:SecurityKey"];
var issuer = builder.Configuration["JwtSettings:Issuer"];
var audience = builder.Configuration["JwtSettings:Audience"];

builder.Services.AddAuthentication(options =>
{
	// Varsayýlan scheme'leri tanýmlýyoruz
	options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme; // Artýk varsayýlan olarak JWT'yi kullan
	options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
	options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
})

	// 2.1. Google Harici Saðlayýcý
	.AddGoogle(googleOptions =>
	{
		googleOptions.ClientId = builder.Configuration["Authentication:Google:ClientId"]!;
		googleOptions.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"]!;
		googleOptions.Scope.Add("profile");
		googleOptions.Scope.Add("email");
	})

	// 2.2. JWT Bearer Doðrulamasý (14. Adým)
	.AddJwtBearer(options =>
	{
		options.TokenValidationParameters = new TokenValidationParameters
		{
			// Token'ý imzalayan anahtarý doðrula (TokenService'teki anahtar)
			ValidateIssuerSigningKey = true,
			IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key!)),

			// Issuer ve Audience'ý doðrula
			ValidateIssuer = true,
			ValidIssuer = issuer,
			ValidateAudience = true,
			ValidAudience = audience,

			// Token'ýn geçerlilik süresini doðrula
			ValidateLifetime = true,
			ClockSkew = TimeSpan.Zero // Saat farký toleransýný sýfýrla
		};
	});


// ====================================================================
// 3. COOKIE VE SERVÝS KAYITLARI
// ====================================================================

// Cookie Güvenlik Ayarlarý (Correlation Failed hatasý çözümü için)
builder.Services.Configure<CookiePolicyOptions>(options =>
{
	options.MinimumSameSitePolicy = SameSiteMode.None;
});

builder.Services.ConfigureApplicationCookie(options =>
{
	options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
	options.Cookie.SameSite = SameSiteMode.Lax;
	options.Cookie.HttpOnly = true;
});
builder.Services.ConfigureExternalCookie(options =>
{
	options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
	options.Cookie.SameSite = SameSiteMode.Lax;
	options.Cookie.HttpOnly = true;
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// JWT Token Servisi Kaydý
builder.Services.AddScoped<ITokenService, TokenService>();

// ====================================================================
// 4. MÝDDLEWARE PIPELINE
// ====================================================================

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.UseCookiePolicy(); // Cookie politikasý, UseAuthentication'dan önce gelmeli

app.UseHttpsRedirection();
app.UseRouting();

// JWT doðrulamasýný etkinleþtir
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();