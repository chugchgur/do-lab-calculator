using System.Text.Encodings.Web;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Options;

namespace WebApplication_lab1.Messaging
{
    /// <summary>
    /// Читает результаты (callback) из Kafka и «будит» ожидающий HTTP-запрос по GUID.
    /// </summary>
    public class CalculationResultConsumer : BackgroundService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private readonly CalculationResultStore _store;
        private readonly KafkaOptions _options;
        private readonly ILogger<CalculationResultConsumer> _logger;

        public CalculationResultConsumer(
            CalculationResultStore store,
            IOptions<KafkaOptions> options,
            ILogger<CalculationResultConsumer> logger)
        {
            _store = store;
            _options = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Yield();

            var config = new ConsumerConfig
            {
                BootstrapServers = _options.BootstrapServers,
                GroupId = _options.ResultGroupId,
                AutoOffsetReset = AutoOffsetReset.Earliest,
                EnableAutoCommit = true,
                ClientId = "calculator-result-consumer"
            };

            using var consumer = new ConsumerBuilder<string, string>(config).Build();
            consumer.Subscribe(_options.ResultTopic);
            _logger.LogInformation("Консьюмер результатов подписан на {Topic}", _options.ResultTopic);

            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    ConsumeResult<string, string>? consumeResult;

                    try
                    {
                        consumeResult = consumer.Consume(TimeSpan.FromMilliseconds(200));
                    }
                    catch (ConsumeException ex)
                    {
                        _logger.LogError(ex, "Ошибка чтения результатов из Kafka");
                        continue;
                    }
                    catch (KafkaException ex)
                    {
                        _logger.LogError(ex, "Ошибка Kafka, повтор через секунду");
                        await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                        continue;
                    }

                    if (consumeResult?.Message is null)
                    {
                        continue;
                    }

                    try
                    {
                        var message = JsonSerializer.Deserialize<DataInputVariantMessage>(
                            consumeResult.Message.Value, JsonOptions);

                        if (message is null)
                        {
                            continue;
                        }

                        // GUID берём из ключа сообщения (он же — идентификатор корреляции).
                        if (!Guid.TryParse(consumeResult.Message.Key, out var id))
                        {
                            _logger.LogWarning("Некорректный ключ сообщения: {Key}", consumeResult.Message.Key);
                            continue;
                        }

                        var result = new CalculationResult(
                            id,
                            message.Result,
                            message.Error,
                            message.ID_DataInputVariant == 0 ? null : message.ID_DataInputVariant);

                        _store.Complete(result);
                        _logger.LogInformation("Получен результат {Id}", id);
                    }
                    catch (JsonException ex)
                    {
                        _logger.LogError(ex, "Не удалось разобрать результат: {Json}", consumeResult.Message.Value);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Ошибка обработки результата");
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // штатная остановка
            }
            finally
            {
                consumer.Close();
            }
        }
    }
}
