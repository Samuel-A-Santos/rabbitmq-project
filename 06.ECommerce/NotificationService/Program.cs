using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared;


Console.WriteLine("🚀 RabbitMQ E-Commerce - Notification Service");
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

    SetupNotificationInfrastructure(channel, logger);

    var notificationCount = 0;

    var generalConsumer = new EventingBasicConsumer(channel);
    generalConsumer.Received += async (model, eventArgs) =>
    {
        await ProcessGeneralNotification(eventArgs, logger);
    };

    var paymentConsumer = new EventingBasicConsumer(channel);
    paymentConsumer.Received += async (model, eventArgs) =>
    {
        await ProcessPaymentNotification(eventArgs, logger);
    };

    channel.BasicConsume("general_notifications_queue", true, generalConsumer);
    channel.BasicConsume("payment_notifications_queue", true, paymentConsumer);

    logger.LogInformation("🔔 Notification Service iniciado e aguardando eventos...");
    Console.WriteLine("👀 Aguardando notificações para enviar! (Pressione Ctrl+C para parar)");
    Console.WriteLine();

    var cancellationToken = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cancellationToken.Cancel();
        logger.LogInformation("🛑 Parando Notification Service...");
    };

    var reportTimer = new Timer((_) =>
    {
        logger.LogInformation("📊 Total de notificações enviadas: {Count}", notificationCount);
    }, null, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));

    while (!cancellationToken.Token.IsCancellationRequested)
    {
        await Task.Delay(100);
    }

    reportTimer.Dispose();
    logger.LogInformation("📊 Total final de notificações: {Count}", notificationCount);
}
catch (Exception ex)
{
    logger.LogError(ex, "❌ Erro no Notification Service");
    Console.WriteLine("🔧 Certifique-se de que o RabbitMQ está rodando:");
    Console.WriteLine("   docker-compose up -d");
    Environment.Exit(1);
}

logger.LogInformation("👋 Notification Service finalizado!");

static void SetupNotificationInfrastructure(IModel channel, ILogger logger)
{
    channel.ExchangeDeclare("general_notifications", ExchangeType.Fanout, true);
    channel.ExchangeDeclare("payment_results", ExchangeType.Topic, true);
    
    var generalQueue = channel.QueueDeclare("general_notifications_queue", false, true, true, null);
    var paymentQueue = channel.QueueDeclare("payment_notifications_queue", false, true, true, null);
    
    channel.QueueBind(generalQueue.QueueName, "general_notifications", "");
    channel.QueueBind(paymentQueue.QueueName, "payment_results", "payment.*");
    
    logger.LogInformation("🔔 Infraestrutura de notificações configurada");
}

static async Task ProcessGeneralNotification(BasicDeliverEventArgs eventArgs, ILogger logger)
{
    var body = eventArgs.Body.ToArray();
    var json = Encoding.UTF8.GetString(body);
    
    try
    {
        var notification = JsonSerializer.Deserialize<JsonElement>(json);
        var type = notification.GetProperty("Type").GetString();
        var title = notification.GetProperty("Title").GetString();
        var message = notification.GetProperty("Message").GetString();
        var orderId = notification.GetProperty("OrderId").GetString();
        var amount = notification.GetProperty("Amount").GetDecimal();


        logger.LogInformation("🔔 Notificação Geral Recebida:");
        logger.LogInformation("    📧 Tipo: {Type}", type);
        logger.LogInformation("    📝 Título: {Title}", title);
        logger.LogInformation("    💬 Mensagem: {Message}", message);

        await SendNotifications(type ?? "", orderId ?? "", amount, message ?? "", logger);
        
        logger.LogInformation("✅ Notificação geral processada com sucesso!");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "❌ Erro ao processar notificação geral");
    }
    
    Console.WriteLine();
}

static async Task ProcessPaymentNotification(BasicDeliverEventArgs eventArgs, ILogger logger)
{
    var body = eventArgs.Body.ToArray();
    var json = Encoding.UTF8.GetString(body);
    var routingKey = eventArgs.RoutingKey;
    
    try
    {
        var paymentEvent = JsonSerializer.Deserialize<JsonElement>(json);
        var orderId = paymentEvent.GetProperty("OrderId").GetString();
        var customerId = paymentEvent.GetProperty("CustomerId").GetString();
        var amount = paymentEvent.GetProperty("Amount").GetDecimal();
        var result = paymentEvent.GetProperty("Result").GetString();
        var transactionId = paymentEvent.GetProperty("TransactionId").GetString();


        logger.LogInformation("💳 Notificação de Pagamento Recebida via '{RoutingKey}':", routingKey);
        logger.LogInformation("    🛒 Pedido: {OrderId}", orderId);
        logger.LogInformation("    👤 Cliente: {CustomerId}", customerId);
        logger.LogInformation("    💰 Valor: R$ {Amount:F2}", amount);
        logger.LogInformation("    📊 Resultado: {Result}", result);
        logger.LogInformation("    🔖 Transação: {TransactionId}", transactionId);

        await SendPaymentNotifications(result ?? "", orderId ?? "", customerId ?? "", amount, transactionId ?? "", logger);
        
        logger.LogInformation("✅ Notificação de pagamento processada com sucesso!");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "❌ Erro ao processar notificação de pagamento");
    }
    
    Console.WriteLine();
}

static async Task SendNotifications(string type, string orderId, decimal amount, string message, ILogger logger)
{
    logger.LogInformation("📧 Enviando email para cliente...");
    await Task.Delay(300);
    
    logger.LogInformation("📱 Enviando push notification...");
    await Task.Delay(200);
    
    logger.LogInformation("💬 Postando no Slack channel #orders...");
    await Task.Delay(150);
    
    if (amount > 500)
    {
        logger.LogInformation("📞 Enviando SMS para pedidos de alto valor...");
        await Task.Delay(250);
    }
}

static async Task SendPaymentNotifications(string result, string orderId, string customerId, decimal amount, string transactionId, ILogger logger)
{
    if (result == "approved")
    {
        logger.LogInformation("✅ Enviando confirmação de pagamento aprovado:");
        logger.LogInformation("    📧 Email de confirmação para o cliente");
        await Task.Delay(400);
        
        logger.LogInformation("    📱 Push: 'Seu pagamento foi aprovado!'");
        await Task.Delay(200);
        
        logger.LogInformation("    💾 Atualizando sistema de faturamento");
        await Task.Delay(300);
        
        logger.LogInformation("    📊 Registrando no analytics");
        await Task.Delay(150);
    }
    else if (result == "rejected")
    {
        logger.LogInformation("❌ Enviando notificação de pagamento rejeitado:");
        logger.LogInformation("    📧 Email explicando a rejeição");
        await Task.Delay(350);
        
        logger.LogInformation("    📱 Push: 'Problema com seu pagamento'");
        await Task.Delay(200);
        
        logger.LogInformation("    🔄 Sugerindo métodos alternativos de pagamento");
        await Task.Delay(250);
        
        logger.LogInformation("    📞 Agendando ligação do suporte se valor > R$ 1000");
        if (amount > 1000)
        {
            await Task.Delay(200);
        }
    }
}
