namespace WebApplication_lab1.Messaging
{
    public class KafkaOptions
    {
        public string BootstrapServers { get; set; } = "localhost:9094";
        public string RequestTopic { get; set; } = "calculation-requests";
        public string ResultTopic { get; set; } = "calculation-results";
        public string RequestGroupId { get; set; } = "calculator-request-group";
        public string ResultGroupId { get; set; } = "calculator-result-group";
    }
}
