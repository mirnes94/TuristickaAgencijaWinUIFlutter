using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using TuristickaAgencija.Model.Messages;

namespace TuristickaAgencija.Subscriber
{
    public class NotifikacijeWorker : BackgroundService
    {
        public const string RedZaPonavljanje = NotifikacijaPoruka.RedPoruka + ".ponovi";
        public const string RedNeuspjelih = NotifikacijaPoruka.RedPoruka + ".neuspjele";
        private const string ZaglavljePokusaj = "x-pokusaj";
        private const int NajvisePokusaja = 5;
        private static readonly TimeSpan PauzaIzmedjuPokusaja = TimeSpan.FromSeconds(30);

        private readonly RabbitMqOptions _options;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<NotifikacijeWorker> _logger;
        private IConnection _connection;
        private IModel _channel;

        public NotifikacijeWorker(IOptions<RabbitMqOptions> options, IEmailSender emailSender, ILogger<NotifikacijeWorker> logger)
        {
            _options = options.Value;
            _emailSender = emailSender;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await PoveziSeAsync(stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(_channel);
            consumer.Received += async (_, ea) =>
            {
                await ObradiAsync(ea, stoppingToken);
            };

            _channel.BasicConsume(queue: NotifikacijaPoruka.RedPoruka, autoAck: false, consumer: consumer);
            _logger.LogInformation("Subscriber slusa red {Red}.", NotifikacijaPoruka.RedPoruka);

            try
            {
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (TaskCanceledException)
            {
            }
        }

        private async Task ObradiAsync(BasicDeliverEventArgs ea, CancellationToken stoppingToken)
        {
            var body = ea.Body.ToArray();
            var pokusaj = BrojPokusaja(ea.BasicProperties) + 1;
            try
            {
                var poruka = JsonSerializer.Deserialize<NotifikacijaPoruka>(Encoding.UTF8.GetString(body));
                _logger.LogInformation("Primljena poruka {Tip} za {Email}.", poruka?.Tip, poruka?.PrimalacEmail);
                if (poruka != null)
                {
                    await _emailSender.PosaljiAsync(poruka, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                var ponovi = ex is not JsonException and not FormatException && pokusaj < NajvisePokusaja;
                _logger.LogError(ex, "Slanje poruke nije uspjelo (pokušaj {Pokusaj}/{Max}), poruka ide u red {Red}.",
                    pokusaj, NajvisePokusaja, ponovi ? RedZaPonavljanje : RedNeuspjelih);
                Proslijedi(ponovi ? RedZaPonavljanje : RedNeuspjelih, body, ea.BasicProperties.Type, pokusaj);
            }

            _channel.BasicAck(ea.DeliveryTag, multiple: false);
        }

        private void Proslijedi(string red, byte[] body, string tip, int pokusaj)
        {
            var properties = _channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.ContentType = "application/json";
            properties.Type = tip ?? string.Empty;
            properties.Headers = new Dictionary<string, object> { { ZaglavljePokusaj, pokusaj } };
            _channel.BasicPublish(exchange: string.Empty, routingKey: red, basicProperties: properties, body: body);
        }

        private static int BrojPokusaja(IBasicProperties properties) =>
            properties.Headers != null && properties.Headers.TryGetValue(ZaglavljePokusaj, out var broj) ? Convert.ToInt32(broj) : 0;

        private async Task PoveziSeAsync(CancellationToken stoppingToken)
        {
            var factory = new ConnectionFactory
            {
                HostName = _options.Host,
                Port = _options.Port,
                UserName = _options.Username,
                Password = _options.Password,
                VirtualHost = _options.VirtualHost,
                DispatchConsumersAsync = true,
                AutomaticRecoveryEnabled = true
            };

            for (var pokusaj = 1; ; pokusaj++)
            {
                try
                {
                    _connection = factory.CreateConnection("turisticka-agencija-subscriber");
                    _channel = _connection.CreateModel();
                    _channel.QueueDeclare(
                        queue: NotifikacijaPoruka.RedPoruka,
                        durable: true,
                        exclusive: false,
                        autoDelete: false,
                        arguments: null);

                    _channel.QueueDeclare(
                        queue: RedZaPonavljanje,
                        durable: true,
                        exclusive: false,
                        autoDelete: false,
                        arguments: new Dictionary<string, object>
                        {
                            { "x-dead-letter-exchange", string.Empty },
                            { "x-dead-letter-routing-key", NotifikacijaPoruka.RedPoruka },
                            { "x-message-ttl", (int)PauzaIzmedjuPokusaja.TotalMilliseconds }
                        });
                    _channel.QueueDeclare(queue: RedNeuspjelih, durable: true, exclusive: false, autoDelete: false, arguments: null);
                    _channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);
                    _logger.LogInformation("Povezan na RabbitMQ ({Host}:{Port}).", _options.Host, _options.Port);
                    return;
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogWarning("RabbitMQ nije dostupan (pokusaj {Pokusaj}): {Poruka}", pokusaj, ex.Message);
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
            }
        }

        public override void Dispose()
        {
            _channel?.Dispose();
            _connection?.Dispose();
            base.Dispose();
        }
    }
}
