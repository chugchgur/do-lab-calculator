using System.Text.Json.Serialization;

namespace WebApplication_lab1.Messaging
{
    /// <summary>
    /// Сообщение Kafka в форме записи DataInputVariant.
    /// Запрос: ID_DataInputVariant = 0, Result = null.
    /// Консьюмер заполняет Result и ID_DataInputVariant после сохранения в БД.
    /// </summary>
    public class DataInputVariantMessage
    {
        public int ID_DataInputVariant { get; set; }

        public double Operand_1 { get; set; }

        public double Operand_2 { get; set; }

        public string Type_operation { get; set; } = "+";

        public double? Result { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Error { get; set; }
    }
}
