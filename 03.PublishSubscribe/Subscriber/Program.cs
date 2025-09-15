using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared;


var serviceType = args.Length > 0 ? args[0] : 
                 Environment.GetEnvironmentVariable("SERVICE_TYPE") ?? 
                 GetRandomServiceType();

var serviceEmoji = GetServiceEmoji(serviceType);

Console.WriteLine($"🚀 RabbitMQ Tutorial #3 - {serviceEmoji} {serviceType} Subscriber");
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

    const string exchangeName = "notifications";
    channel.ExchangeDeclare(
        exchange: exchangeName,
        type: ExchangeType.Fanout,
        durable: true,
        autoDelete: false,
        arguments: null);

    var queueDeclareResult = channel.QueueDeclare(
        queue: "",          // Nome vazio = RabbitMQ gera nome único
        durable: false,     // Fila temporária
        exclusive: true,    // Exclusiva para esta conexão
        autoDelete: true,   // Deletada quando conexão fecha
        arguments: null);

    var queueName = queueDeclareResult.QueueName;

    channel.QueueBind(
        queue: queueName,
        exchange: exchangeName,
        routingKey: "");    // Ignorado em fanout

    logger.LogInformation("📦 Fila temporária '{QueueName}' criada e vinculada ao exchange!", queueName);
    logger.LogInformation("🔗 {ServiceType} conectado para receber notificações!", serviceType);

    var consumer = new EventingBasicConsumer(channel);
    
    consumer.Received += async (model, eventArgs) =>
    {
        var body = eventArgs.Body.ToArray();
        var json = Encoding.UTF8.GetString(body);
        
        try
        {
            var notification = JsonSerializer.Deserialize<JsonElement>(json);
            var message = notification.GetProperty("Message").GetString();
            var type = notification.GetProperty("Type").GetString();
            var priority = notification.GetProperty("Priority").GetInt32();
            var timestamp = notification.GetProperty("Timestamp").GetDateTime();

            logger.LogInformation("📨 [{ServiceType}] Nova notificação recebida:", serviceType);
            logger.LogInformation("    💬 Mensagem: {Message}", message);
            logger.LogInformation("    🏷️  Tipo: {Type}", type);
            logger.LogInformation("    ⚡ Prioridade: {Priority}", priority);

            await ProcessNotification(serviceType, message, type, priority, logger);
            
            logger.LogInformation("✅ [{ServiceType}] Notificação processada com sucesso!", serviceType);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "❌ [{ServiceType}] Erro ao processar notificação", serviceType);
        }
        
        Console.WriteLine(); // Linha em branco para separar notificações
    };

    channel.BasicConsume(
        queue: queueName,
        autoAck: true,
        consumer: consumer);

    logger.LogInformation("🔄 [{ServiceType}] Aguardando notificações...", serviceType);
    Console.WriteLine($"👀 {serviceEmoji} {serviceType} está escutando! (Pressione Ctrl+C para parar)");
    Console.WriteLine();

    var cancellationToken = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cancellationToken.Cancel();
        logger.LogInformation("🛑 [{ServiceType}] Parando subscriber...", serviceType);
    };

    while (!cancellationToken.Token.IsCancellationRequested)
    {
        await Task.Delay(100);
    }
}
catch (Exception ex)
{
    logger.LogError(ex, "❌ [{ServiceType}] Erro no subscriber", serviceType);
    Console.WriteLine("🔧 Certifique-se de que o RabbitMQ está rodando:");
    Console.WriteLine("   docker-compose up -d");
    Environment.Exit(1);
}

logger.LogInformation("👋 [{ServiceType}] Subscriber finalizado!", serviceType);

static async Task ProcessNotification(string serviceType, string? message, string? type, int priority, ILogger logger)
{
    var processingTime = serviceType switch
    {
        "EmailService" => 1000,      // 1 segundo
        "SMSService" => 500,         // 0.5 segundos  
        "PushService" => 200,        // 0.2 segundos
        "SlackService" => 800,       // 0.8 segundos
        "DatabaseLogger" => 300,     // 0.3 segundos
        _ => 600                     // 0.6 segundos padrão
    };

    processingTime = processingTime / priority;
    
    logger.LogInformation("⚙️  [{ServiceType}] Processando por {Time}ms...", serviceType, processingTime);
    await Task.Delay(processingTime);

    switch (serviceType)
    {
        case "EmailService":
            logger.LogInformation("📧 [{ServiceType}] Email enviado para lista de usuários", serviceType);
            break;
        case "SMSService":
            logger.LogInformation("📱 [{ServiceType}] SMS enviado para números cadastrados", serviceType);
            break;
        case "PushService":
            logger.LogInformation("🔔 [{ServiceType}] Push notification enviada para dispositivos", serviceType);
            break;
        case "SlackService":
            logger.LogInformation("💬 [{ServiceType}] Mensagem postada no canal #notifications", serviceType);
            break;
        case "DatabaseLogger":
            logger.LogInformation("💾 [{ServiceType}] Notificação registrada no banco de dados", serviceType);
            break;
        default:
            logger.LogInformation("🔄 [{ServiceType}] Processamento específico executado", serviceType);
            break;
    }
}

static string GetRandomServiceType()
{
    var services = new[] { "EmailService", "SMSService", "PushService", "SlackService", "DatabaseLogger" };
    return services[Random.Shared.Next(services.Length)];
}

static string GetServiceEmoji(string serviceType)
{
    return serviceType switch
    {
        "EmailService" => "📧",
        "SMSService" => "📱",
        "PushService" => "🔔",
        "SlackService" => "💬",
        "DatabaseLogger" => "💾",
        _ => "🔄"
    };
}
