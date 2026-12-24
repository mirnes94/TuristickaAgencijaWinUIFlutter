using TuristickaAgencija.Model.Messages;

namespace TuristickaAgencija.Services.Messaging
{
    public interface IMessageProducer
    {
        void Posalji(NotifikacijaPoruka poruka);
    }
}
