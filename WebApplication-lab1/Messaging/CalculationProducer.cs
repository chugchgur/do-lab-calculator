using System.Text.Encodings.Web;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Options;

namespace WebApplication_lab1.Messaging
{
    /// <summary>
    /// Продюсер Kafka. Регистрируется как singleton: IProducer потокобезопасен.
    /// </summary>
    public class CalculationProducer : IAsyncDisposable
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private readonly IProducer<string, string> _producer;
        private readonly KafkaOptions _options;
        private readonly ILogger<CalculationProducer> _logger;

        public CalculationProducer(IOptions<KafkaOptions> options, ILogger<CalculationProducer> logger)
        {
            _options = options.Value;
            _logger = logger;

            var config = new ProducerConfig
            {
                BootstrapServers = _options.BootstrapServers,
                ClientId = "calculator-web",
                MessageTimeoutMs = 5000,
                RequestTimeoutMs = 5000
            };

            _producer = new ProducerBuilder<string, string>(config).Build();
        }

        public async Task SendRequestAsync(Guid id, DataInputVariantMessage message, CancellationToken cancellationToken = default)
        {
            var kafkaMessage = new Message<string, string>
            {
                Key = id.ToString(),
                Value = JsonSerializer.Serialize(message, JsonOptions)
            };

            var delivery = await _producer.ProduceAsync(_options.RequestTopic, kafkaMessage, cancellationToken);

            _logger.LogInformation(
                "Отправлен запрос {Id} в {Topic} [{Partition}@{Offset}]",
                id, delivery.Topic, delivery.Partition.Value, delivery.Offset.Value);
        }

        public async Task SendResultAsync(Guid id, DataInputVariantMessage message, CancellationToken cancellationToken = default)
        {
            var kafkaMessage = new Message<string, string>
            {
                Key = id.ToString(),
                Value = JsonSerializer.Serialize(message, JsonOptions)
            };

            var delivery = await _producer.ProduceAsync(_options.ResultTopic, kafkaMessage, cancellationToken);

            _logger.LogInformation("Отправлен результат {Id} в {Topic}", id, delivery.Topic);
        }

        public ValueTask DisposeAsync()
        {
            _producer.Flush(TimeSpan.FromSeconds(5));
            _producer.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
