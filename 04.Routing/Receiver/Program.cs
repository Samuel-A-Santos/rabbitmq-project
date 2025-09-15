using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared;

var routingKey = Environment.GetEnvironmentVariable("ROUTING_KEY") ?? "info";

Console.WriteLine($"🚀 RabbitMQ Tutorial #4 - Routing Receiver [{routingKey.ToUpper()}]");
Console.WriteLine(new string('=', 60));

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

    var queueDeclareResult = channel.QueueDeclare(
        queue: $"{routingKey}_logs",
        durable: true,
        exclusive: false,
        autoDelete: false,
        arguments: null);

    var queueName = queueDeclareResult.QueueName;

    channel.QueueBind(
        queue: queueName,
        exchange: exchangeName,
        routingKey: routingKey);

    logger.LogInformation("📦 Fila '{QueueName}' criada e vinculada ao routing key '{RoutingKey}'!", queueName, routingKey);

    var consumer = new EventingBasicConsumer(channel);
    
    consumer.Received += async (model, eventArgs) =>
    {
        var body = eventArgs.Body.ToArray();
        var json = Encoding.UTF8.GetString(body);
        
        try
        {
            var logEntry = JsonSerializer.Deserialize<JsonElement>(json);
            var level = logEntry.GetProperty("Level").GetString();
            var message = logEntry.GetProperty("Message").GetString();
            var timestamp = logEntry.GetProperty("Timestamp").GetDateTime();
            var source = logEntry.GetProperty("Source").GetString();

            var emoji = level switch
            {
                "info" => "ℹ️",
                "warning" => "⚠️",
                "error" => "❌",
                _ => "📝"
            };

            logger.LogInformation("{Emoji} [{Level}] Log recebido:", emoji, level?.ToUpper());
            logger.LogInformation("    📝 Mensagem: {Message}", message);
            logger.LogInformation("    🕒 Timestamp: {Timestamp}", timestamp);
            logger.LogInformation("    📍 Source: {Source}", source);

            await ProcessLog(level!, message!, logger);
            
            logger.LogInformation("✅ Log processado com sucesso!");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "❌ Erro ao processar log");
        }
        
        Console.WriteLine();
    };

    channel.BasicConsume(
        queue: queueName,
        autoAck: true,
        consumer: consumer);

    logger.LogInformation("🔄 Aguardando logs com routing key '{RoutingKey}'...", routingKey);
    Console.WriteLine($"👀 Escutando logs [{routingKey.ToUpper()}]! (Pressione Ctrl+C para parar)");
    Console.WriteLine();

    var cancellationToken = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cancellationToken.Cancel();
        logger.LogInformation("🛑 Parando receiver...");
    };

    while (!cancellationToken.Token.IsCancellationRequested)
    {
        await Task.Delay(100);
    }
}
catch (Exception ex)
{
    logger.LogError(ex, "❌ Erro no receiver");
    Console.WriteLine("🔧 Certifique-se de que o RabbitMQ está rodando:");
    Console.WriteLine("   docker-compose up -d");
    Environment.Exit(1);
}

logger.LogInformation("👋 Receiver finalizado!");

static async Task ProcessLog(string level, string message, ILogger logger)
{
    var processingTime = level switch
    {
        "info" => 200,
        "warning" => 500,
        "error" => 1000,
        _ => 300
    };

    logger.LogInformation("⚙️  Processando log por {Time}ms...", processingTime);
    await Task.Delay(processingTime);

    switch (level)
    {
        case "info":
            logger.LogInformation("📊 Log de informação registrado no sistema");
            break;
        case "warning":
            logger.LogInformation("⚠️  Alerta enviado para administradores");
            break;
        case "error":
            logger.LogInformation("🚨 Incident criado no sistema de monitoramento");
            break;
    }
}
