using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using TuristickaAgencija.Services.Auth;
using TuristickaAgencija.Services.Security;

namespace TuristickaAgencija.WebAPI.Security
{
    public static class JwtSetup
    {
        public static void DodajJwtPrijavu(this WebApplicationBuilder builder)
        {
            var jwt = builder.Configuration.GetSection(JwtOptions.Sekcija).Get<JwtOptions>() ?? new JwtOptions();
            if (string.IsNullOrWhiteSpace(jwt.Kljuc) && builder.Environment.IsDevelopment())
            {
                jwt.Kljuc = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
                Console.WriteLine("UPOZORENJE: Jwt:Kljuc nije podešen, koristi se privremeni ključ.");
            }
            if (string.IsNullOrWhiteSpace(jwt.Kljuc) || jwt.Kljuc.Length < 32)
            {
                throw new InvalidOperationException("Jwt:Kljuc nije podešen ili je kraći od 32 znaka (vidi .env, varijabla Jwt__Kljuc).");
            }

            builder.Services.AddSingleton(Microsoft.Extensions.Options.Options.Create(jwt));
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
            {
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Izdavac,
                    ValidAudience = jwt.Publika,
                    IssuerSigningKey = jwt.KljucZaPotpis(),
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
                o.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var auth = context.HttpContext.RequestServices.GetRequiredService<IAuthService>();
                        if (!await auth.SesijaVaziAsync(context.Principal.SesijaId()))
                        {
                            context.Fail("Sesija je istekla.");
                        }
                    }
                };
            });
            builder.Services.AddAuthorization();
        }
    }
}
