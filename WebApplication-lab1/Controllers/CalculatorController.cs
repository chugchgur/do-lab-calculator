using Microsoft.AspNetCore.Mvc;
using WebApplication_lab1.Data;
using WebApplication_lab1.Messaging;
using WebApplication_lab1.Models;

namespace WebApplication_lab1.Controllers
{
    public class CalculatorController : Controller
    {
        private readonly CalculatorDbContext _db;
        private readonly CalculationProducer _producer;
        private readonly CalculationResultStore _resultStore;
        private readonly ILogger<CalculatorController> _logger;

        public CalculatorController(
            CalculatorDbContext db,
            CalculationProducer producer,
            CalculationResultStore resultStore,
            ILogger<CalculatorController> logger)
        {
            _db = db;
            _producer = producer;
            _resultStore = resultStore;
            _logger = logger;
        }

        // Пользователь -> GUID -> ввод данных
        [HttpGet]
        public IActionResult Index()
        {
            var model = new CalculatorViewModel();
            model.Recent = LoadRecent();
            return View(model);
        }

        // Ввод данных -> Kafka (producer) -> расчёт и сохранение в БД (consumer)
        // -> Kafka (callback) -> вывод результатов -> GUID
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(CalculatorViewModel model, CancellationToken cancellationToken)
        {
            if (model.RequestId == Guid.Empty)
            {
                model.RequestId = Guid.NewGuid();
            }

            if (ModelState.IsValid)
            {
                // Сначала регистрируем ожидание ответа по GUID, потом отправляем запрос.
                var pending = _resultStore.Register(model.RequestId);

                try
                {
                    var request = new DataInputVariantMessage
                    {
                        ID_DataInputVariant = 0,
                        Operand_1 = model.Operand1,
                        Operand_2 = model.Operand2,
                        Type_operation = model.Operation,
                        Result = null
                    };

                    await _producer.SendRequestAsync(model.RequestId, request, cancellationToken);

                    var result = await pending.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);

                    if (!string.IsNullOrEmpty(result.Error))
                    {
                        model.ErrorMessage = result.Error;
                    }
                    else
                    {
                        model.Result = result.Result;
                        model.SavedId = result.SavedId;
                    }
                }
                catch (TimeoutException)
                {
                    model.ErrorMessage = "Превышено время ожидания ответа от Kafka.";
                }
                catch (OperationCanceledException)
                {
                    model.ErrorMessage = "Запрос отменён.";
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка обработки операции {RequestId}", model.RequestId);
                    model.ErrorMessage = ex.Message;
                }
                finally
                {
                    _resultStore.Remove(model.RequestId);
                }
            }

            model.Recent = LoadRecent();
            return View(model);
        }

        private List<DataInputVariant> LoadRecent()
        {
            return _db.DataInputVariants
                .OrderByDescending(x => x.ID_DataInputVariant)
                .Take(10)
                .ToList();
        }
    }
}
