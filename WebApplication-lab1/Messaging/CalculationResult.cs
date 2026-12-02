namespace WebApplication_lab1.Messaging
{
    /// <summary>
    /// Результат расчёта (callback), публикуемый в Kafka после сохранения в БД.
    /// </summary>
    public record CalculationResult(
        Guid Id,
        double? Result,
        string? Error,
        int? SavedId);
}
