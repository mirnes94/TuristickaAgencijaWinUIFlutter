using System.Security.Cryptography;
using TuristickaAgencija.Services.Security;

namespace TuristickaAgencija.WebAPI.Security
{
    public static class TajnePostavke
    {
        public static void ProvjeriTajnePostavke(this WebApplicationBuilder builder)
        {
            if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("TuristickaAgencija")))
            {
                throw new InvalidOperationException(
                    "Konekcija na bazu nije podešena (ConnectionStrings:TuristickaAgencija). U Dockeru se čita iz .env, a lokalno iz user-secrets (vidi README).");
            }

            if (string.IsNullOrWhiteSpace(builder.Configuration["Verifikacija:Kljuc"]))
            {
                if (!builder.Environment.IsDevelopment())
                {
                    throw new InvalidOperationException("Verifikacija:Kljuc nije podešen (vidi .env, varijabla Verifikacija__Kljuc).");
                }

                var kljuc = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
                builder.Services.PostConfigure<VerifikacijaOptions>(o => o.Kljuc = kljuc);
                Console.WriteLine("UPOZORENJE: Verifikacija:Kljuc nije podešen, koristi se privremeni ključ.");
            }
        }
    }
}
