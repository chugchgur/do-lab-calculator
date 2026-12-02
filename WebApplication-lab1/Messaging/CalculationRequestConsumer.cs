using System.Text.Encodings.Web;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Options;
using WebApplication_lab1.Data;
using WebApplication_lab1.Models;

namespace WebApplication_lab1.Messaging
{
    /// <summary>
    /// Читает запросы на расчёт, выполняет операцию, сохраняет в MariaDB
    /// и публикует результат (callback) обратно в Kafka.
    /// </summary>
    public class CalculationRequestConsumer : BackgroundService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly CalculationProducer _producer;
        private readonly KafkaOptions _options;
        private readonly ILogger<CalculationRequestConsumer> _logger;

        public CalculationRequestConsumer(
            IServiceScopeFactory scopeFactory,
            CalculationProducer producer,
            IOptions<KafkaOptions> options,
            ILogger<CalculationRequestConsumer> logger)
        {
            _scopeFactory = scopeFactory;
            _producer = producer;
            _options = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Yield();

            var config = new ConsumerConfig
            {
                BootstrapServers = _options.BootstrapServers,
                GroupId = _options.RequestGroupId,
                AutoOffsetReset = AutoOffsetReset.Earliest,
                EnableAutoCommit = true,
                ClientId = "calculator-request-consumer"
            };

            using var consumer = new ConsumerBuilder<string, string>(config).Build();
            consumer.Subscribe(_options.RequestTopic);
            _logger.LogInformation("Консьюмер запросов подписан на {Topic}", _options.RequestTopic);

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
                        _logger.LogError(ex, "Ошибка чтения из Kafka");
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
                        await ProcessAsync(consumeResult.Message.Key, consumeResult.Message.Value, stoppingToken);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Не удалось обработать сообщение");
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

        private async Task ProcessAsync(string key, string json, CancellationToken cancellationToken)
        {
            DataInputVariantMessage? message;

            try
            {
                message = JsonSerializer.Deserialize<DataInputVariantMessage>(json, JsonOptions);
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Не удалось разобрать сообщение: {Json}", json);
                return;
            }

            if (message is null)
            {
                return;
            }

            var id = Guid.TryParse(key, out var parsed) ? parsed : Guid.NewGuid();

            try
            {
                var value = message.Type_operation switch
                {
                    "+" => message.Operand_1 + message.Operand_2,
                    "-" => message.Operand_1 - message.Operand_2,
                    "*" => message.Operand_1 * message.Operand_2,
                    "/" when message.Operand_2 != 0 => message.Operand_1 / message.Operand_2,
                    "/" => throw new DivideByZeroException("Деление на ноль не допустимо."),
                    _ => throw new ArgumentException($"Неизвестная операция: {message.Type_operation}")
                };

                // DbContext — scoped, поэтому в фоновом сервисе создаём scope.
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<CalculatorDbContext>();

                var entity = new DataInputVariant
                {
                    Operand_1 = message.Operand_1,
                    Operand_2 = message.Operand_2,
                    Type_operation = message.Type_operation,
                    Result = value
                };

                db.DataInputVariants.Add(entity);
                await db.SaveChangesAsync(cancellationToken);

                message.ID_DataInputVariant = entity.ID_DataInputVariant;
                message.Result = value;
                message.Error = null;

                _logger.LogInformation(
                    "Операция {Id} сохранена в БД, ID_DataInputVariant={SavedId}",
                    id, entity.ID_DataInputVariant);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка обработки запроса {Id}", id);
                message.Result = null;
                message.Error = ex.Message;
            }

            try
            {
                await _producer.SendResultAsync(id, message, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Не удалось отправить результат {Id} в Kafka", id);
            }
        }
    }
}
