using Microsoft.AspNetCore.Mvc;
using WebApplication_lab1.Models;

namespace WebApplication_lab1.Controllers
{
    public class CalculatorController : Controller
    {
        // Пользователь -> GUID -> ввод данных
        [HttpGet]
        public IActionResult Index()
        {
            return View(new CalculatorViewModel());
        }

        // Ввод данных -> расчёт -> вывод результатов -> GUID
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(CalculatorViewModel model)
        {
            if (model.RequestId == Guid.Empty)
            {
                model.RequestId = Guid.NewGuid();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                model.Result = model.Operation switch
                {
                    "+" => model.Operand1 + model.Operand2,
                    "-" => model.Operand1 - model.Operand2,
                    "*" => model.Operand1 * model.Operand2,
                    "/" when model.Operand2 != 0 => model.Operand1 / model.Operand2,
                    "/" => throw new DivideByZeroException("Деление на ноль невозможно."),
                    _ => throw new ArgumentException($"Неизвестная операция: {model.Operation}")
                };
            }
            catch (Exception ex)
            {
                model.ErrorMessage = ex.Message;
            }

            return View(model);
        }
    }
}
