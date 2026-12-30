namespace CommerceFlow.Messaging.RabbitMq.Messaging;

public abstract class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; set; } = string.Empty;
    public int Port { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ExchangeName { get; set; } = string.Empty;
    public string VirtualHost { get; set; } = string.Empty;
    public int MaxRetryAttemp { get; set; }
}
