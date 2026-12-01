using System.ComponentModel.DataAnnotations;

namespace WebApplication_lab1.Models
{
    /// <summary>
    /// Модель операции калькулятора.
    /// RequestId (GUID) создаётся на входе и проходит через весь цикл:
    /// ввод -> расчёт -> вывод.
    /// </summary>
    public class CalculatorViewModel
    {
        public Guid RequestId { get; set; } = Guid.NewGuid();

        [Display(Name = "Первое число")]
        public double Operand1 { get; set; }

        [Display(Name = "Второе число")]
        public double Operand2 { get; set; }

        [Display(Name = "Операция")]
        public string Operation { get; set; } = "+";

        public double? Result { get; set; }

        public string? ErrorMessage { get; set; }

        /// <summary>Id сохранённой в БД записи (для подтверждения).</summary>
        public int? SavedId { get; set; }

        /// <summary>Последние операции из БД.</summary>
        public List<DataInputVariant> Recent { get; set; } = new();
    }
}
