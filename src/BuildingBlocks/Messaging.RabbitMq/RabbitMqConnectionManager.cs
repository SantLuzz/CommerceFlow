using CommerceFlow.Messaging.RabbitMq.Messaging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace CommerceFlow.Messaging.RabbitMq;

public sealed class RabbitMqConnectionManager : IAsyncDisposable
{
    private readonly ConnectionFactory _factory;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;
    private bool _disposed;

    public RabbitMqConnectionManager(IOptions<RabbitMqOptions> options)
    {
        var config = options?.Value
            ?? throw new ArgumentNullException(nameof(options));

        _factory = new ConnectionFactory
        {
            HostName = options.Value.HostName,
            Port = options.Value.Port,
            UserName = options.Value.UserName,
            Password = options.Value.Password,
            VirtualHost = options.Value.VirtualHost,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
        };
    }

    public async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            return _connection ??= await _factory.CreateConnectionAsync();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (_disposed) return;
            _disposed = true;

            if (_connection is not null)
                await _connection.DisposeAsync();
        }
        finally
        {
            _gate.Release();
        }
    }
}