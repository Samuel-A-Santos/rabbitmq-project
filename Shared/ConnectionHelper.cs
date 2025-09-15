using RabbitMQ.Client;
using Microsoft.Extensions.Logging;

namespace Shared;

public class ConnectionHelper : IDisposable
{
    private readonly IConnection _connection;
    private readonly ILogger<ConnectionHelper> _logger;
    private bool _disposed = false;

    public ConnectionHelper(ILogger<ConnectionHelper> logger)
    {
        _logger = logger;
        
        try
        {
            var factory = new ConnectionFactory()
            {
                HostName = "localhost",
                Port = 5672,
                UserName = "admin",
                Password = "admin123",
                VirtualHost = "/",
                RequestedHeartbeat = TimeSpan.FromSeconds(60),
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10),
                AutomaticRecoveryEnabled = true
            };

            _connection = factory.CreateConnection();
            _logger.LogInformation("✅ Conexão com RabbitMQ estabelecida com sucesso!");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Erro ao conectar com RabbitMQ. Certifique-se de que o RabbitMQ está rodando.");
            _logger.LogInformation("💡 Execute: docker-compose up -d");
            throw;
        }
    }

    public IModel CreateChannel()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(ConnectionHelper));
            
        return _connection.CreateModel();
    }

    public bool IsConnected => _connection?.IsOpen == true;

    public void Dispose()
    {
        if (!_disposed)
        {
            _connection?.Close();
            _connection?.Dispose();
            _disposed = true;
            _logger.LogInformation("🔌 Conexão com RabbitMQ fechada.");
        }
    }
}


