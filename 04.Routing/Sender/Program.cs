using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using Shared;

Console.WriteLine("🚀 RabbitMQ Tutorial #4 - Routing Sender");
Console.WriteLine(new string('=', 50));

var serviceProvider = new ServiceCollection()
    .AddLogging(builder => builder
        .AddConsole()
        .SetMinimumLevel(LogLevel.Information))
    .BuildServiceProvider();

var logger = serviceProvider.GetRequiredService<ILogger<Program>>();

try
{
    using var connectionHelper = new ConnectionHelper(
        serviceProvider.GetRequiredService<ILogger<ConnectionHelper>>());
    
    using var channel = connectionHelper.CreateChannel();

    const string exchangeName = "direct_logs";
    channel.ExchangeDeclare(
        exchange: exchangeName,
        type: ExchangeType.Direct,
        durable: true,
        autoDelete: false,
        arguments: null);

    logger.LogInformation("📡 Exchange '{ExchangeName}' (direct) declarado!", exchangeName);

    var logLevels = new[] { "info", "warning", "error" };
    var messages = new[]
    {
        ("info", "Aplicação iniciada com sucesso"),
        ("info", "Usuário fez login: admin@example.com"),
        ("warning", "Tentativa de acesso negada para IP 192.168.1.100"),
        ("info", "Backup automático realizado"),
        ("error", "Falha na conexão com banco de dados"),
        ("warning", "Cache está 85% cheio"),
        ("error", "Timeout na API de pagamento"),
        ("info", "Relatório mensal gerado"),
        ("warning", "Disco está 90% cheio"),
        ("error", "Serviço de email não está respondendo")
    };

    Console.WriteLine($"📤 Enviando {messages.Length} logs...\n");

    foreach (var (level, message) in messages)
    {
        var logMessage = new
        {
            Level = level,
            Message = message,
            Timestamp = DateTime.UtcNow,
            Source = "MainApplication"
        };

        var body = Encoding.UTF8.GetBytes(
            System.Text.Json.JsonSerializer.Serialize(logMessage, new System.Text.Json.JsonSerializerOptions 
            { 
                WriteIndented = true 
            }));

        channel.BasicPublish(
            exchange: exchangeName,
            routingKey: level,
            basicProperties: null,
            body: body);

        var emoji = level switch
        {
            "info" => "ℹ️",
            "warning" => "⚠️",
            "error" => "❌",
            _ => "📝"
        };

        logger.LogInformation("{Emoji} [{Level}] Log enviado: {Message}", emoji, level.ToUpper(), message);
        
        await Task.Delay(800);
    }

    Console.WriteLine();
    logger.LogInformation("🎉 Todos os logs foram enviados!");
    Console.WriteLine();
    Console.WriteLine("💡 Para receber logs específicos, execute receivers com routing keys:");
    Console.WriteLine("   ROUTING_KEY=info dotnet run --project 04.Routing/Receiver");
    Console.WriteLine("   ROUTING_KEY=warning dotnet run --project 04.Routing/Receiver");
    Console.WriteLine("   ROUTING_KEY=error dotnet run --project 04.Routing/Receiver");
}
catch (Exception ex)
{
    logger.LogError(ex, "❌ Erro ao enviar logs");
    Console.WriteLine("🔧 Certifique-se de que o RabbitMQ está rodando:");
    Console.WriteLine("   docker-compose up -d");
    Environment.Exit(1);
}

Console.WriteLine("\n👋 Pressione qualquer tecla para sair...");
Console.ReadKey();
