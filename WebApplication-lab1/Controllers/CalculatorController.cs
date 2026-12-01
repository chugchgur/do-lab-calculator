using Microsoft.AspNetCore.Mvc;
using WebApplication_lab1.Data;
using WebApplication_lab1.Models;

namespace WebApplication_lab1.Controllers
{
    public class CalculatorController : Controller
    {
        private readonly CalculatorDbContext _db;

        public CalculatorController(CalculatorDbContext db)
        {
            _db = db;
        }

        // Пользователь -> GUID -> ввод данных
        [HttpGet]
        public IActionResult Index()
        {
            var model = new CalculatorViewModel();
            model.Recent = LoadRecent();
            return View(model);
        }

        // Ввод данных -> расчёт -> сохранение в БД -> вывод результатов -> GUID
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(CalculatorViewModel model)
        {
            if (model.RequestId == Guid.Empty)
            {
                model.RequestId = Guid.NewGuid();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    model.Result = model.Operation switch
                    {
                        "+" => model.Operand1 + model.Operand2,
                        "-" => model.Operand1 - model.Operand2,
                        "*" => model.Operand1 * model.Operand2,
                        "/" when model.Operand2 != 0 => model.Operand1 / model.Operand2,
                        "/" => throw new DivideByZeroException("Деление на ноль не допустимо."),
                        _ => throw new ArgumentException($"Неизвестная операция: {model.Operation}")
                    };

                    // Сохраняем исходные данные и результат в БД.
                    var entity = new DataInputVariant
                    {
                        Operand_1 = model.Operand1,
                        Operand_2 = model.Operand2,
                        Type_operation = model.Operation,
                        Result = model.Result.Value
                    };

                    _db.DataInputVariants.Add(entity);
                    _db.SaveChanges();

                    model.SavedId = entity.ID_DataInputVariant;
                }
                catch (Exception ex)
                {
                    model.ErrorMessage = ex.Message;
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
