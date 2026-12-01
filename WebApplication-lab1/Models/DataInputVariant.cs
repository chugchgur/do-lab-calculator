using System.ComponentModel.DataAnnotations;

namespace WebApplication_lab1.Models
{
    public class DataInputVariant
    {
        public int ID_DataInputVariant { get; set; }

        public double Operand_1 { get; set; }

        public double Operand_2 { get; set; }

        [MaxLength(1)]
        public string Type_operation { get; set; } = "+";

        public double Result { get; set; }
    }
}
