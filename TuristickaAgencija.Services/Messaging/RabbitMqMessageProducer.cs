using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using TuristickaAgencija.Model.Messages;

namespace TuristickaAgencija.Services.Messaging
{
    public sealed class RabbitMqMessageProducer : BackgroundService, IMessageProducer
    {
        private static readonly TimeSpan PauzaNakonGreske = TimeSpan.FromSeconds(5);

        private readonly Channel<NotifikacijaPoruka> _red = Channel.CreateUnbounded<NotifikacijaPoruka>();
        private readonly RabbitMqOptions _options;
        private readonly ILogger<RabbitMqMessageProducer> _logger;
        private IConnection _connection;

        public RabbitMqMessageProducer(IOptions<RabbitMqOptions> options, ILogger<RabbitMqMessageProducer> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        public void Posalji(NotifikacijaPoruka poruka)
        {
            _red.Writer.TryWrite(poruka);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Yield();
            try
            {
                await foreach (var poruka in _red.Reader.ReadAllAsync(stoppingToken))
                {
                    while (!Objavi(poruka))
                    {
                        await Task.Delay(PauzaNakonGreske, stoppingToken);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                if (_red.Reader.Count > 0)
                {
                    _logger.LogWarning("API se gasi, a {Broj} poruka nije poslano na RabbitMQ.", _red.Reader.Count);
                }
            }
        }

        private bool Objavi(NotifikacijaPoruka poruka)
        {
            try
            {
                using var channel = GetConnection().CreateModel();
                channel.QueueDeclare(
                    queue: NotifikacijaPoruka.RedPoruka,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null);
                channel.ConfirmSelect();

                var properties = channel.CreateBasicProperties();
                properties.Persistent = true;
                properties.ContentType = "application/json";
                properties.Type = poruka.Tip;

                channel.BasicPublish(
                    exchange: string.Empty,
                    routingKey: NotifikacijaPoruka.RedPoruka,
                    basicProperties: properties,
                    body: Encoding.UTF8.GetBytes(JsonSerializer.Serialize(poruka)));
                channel.WaitForConfirmsOrDie(TimeSpan.FromSeconds(5));

                _logger.LogInformation("Poslana poruka {Tip} za {Primalac} na RabbitMQ.", poruka.Tip, poruka.PrimalacEmail);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning("RabbitMQ nije dostupan, poruka {Tip} se ponavlja: {Greska}", poruka.Tip, ex.Message);
                return false;
            }
        }

        private IConnection GetConnection()
        {
            if (_connection != null && _connection.IsOpen)
            {
                return _connection;
            }

            _connection?.Dispose();
            _connection = null;

            var factory = new ConnectionFactory
            {
                HostName = _options.Host,
                Port = _options.Port,
                UserName = _options.Username,
                Password = _options.Password,
                VirtualHost = _options.VirtualHost,
                AutomaticRecoveryEnabled = true
            };

            _connection = factory.CreateConnection("turisticka-agencija-api");
            return _connection;
        }

        public override void Dispose()
        {
            _connection?.Dispose();
            base.Dispose();
        }
    }
}
