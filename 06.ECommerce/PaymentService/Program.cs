using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared;
using Shared.Models;


var serviceId = Environment.GetEnvironmentVariable("SERVICE_ID") ?? 
                $"PaymentWorker-{Random.Shared.Next(1000, 9999)}";

Console.WriteLine($"🚀 RabbitMQ E-Commerce - {serviceId}");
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

    SetupPaymentInfrastructure(channel, logger);

    channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

    var processedCount = 0;
    var successCount = 0;
    var failureCount = 0;

    var standardConsumer = new EventingBasicConsumer(channel);
    standardConsumer.Received += async (model, eventArgs) =>
    {
        await ProcessPayment(eventArgs, channel, logger, serviceId, "STANDARD");
    };

    var priorityConsumer = new EventingBasicConsumer(channel);
    priorityConsumer.Received += async (model, eventArgs) =>
    {
        await ProcessPayment(eventArgs, channel, logger, serviceId, "HIGH_PRIORITY");
    };

    channel.BasicConsume("payment_queue", false, standardConsumer);
    channel.BasicConsume("high_priority_payments", false, priorityConsumer);

    logger.LogInformation("💳 [{ServiceId}] Aguardando pedidos para processamento de pagamento...", serviceId);
    Console.WriteLine($"👀 {serviceId} está processando pagamentos! (Pressione Ctrl+C para parar)");
    Console.WriteLine();

    var cancellationToken = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cancellationToken.Cancel();
        logger.LogInformation("🛑 [{ServiceId}] Parando serviço de pagamento...", serviceId);
    };

    var reportTimer = new Timer((_) =>
    {
        logger.LogInformation("📊 [{ServiceId}] Estatísticas: {Processed} processados | ✅ {Success} sucessos | ❌ {Failures} falhas", 
            serviceId, processedCount, successCount, failureCount);
    }, null, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));

    while (!cancellationToken.Token.IsCancellationRequested)
    {
        await Task.Delay(100);
    }

    reportTimer.Dispose();
}
catch (Exception ex)
{
    logger.LogError(ex, "❌ [{ServiceId}] Erro no Payment Service", serviceId);
    Console.WriteLine("🔧 Certifique-se de que o RabbitMQ está rodando:");
    Console.WriteLine("   docker-compose up -d");
    Environment.Exit(1);
}

logger.LogInformation("👋 [{ServiceId}] Payment Service finalizado!", serviceId);

static void SetupPaymentInfrastructure(IModel channel, ILogger logger)
{
    channel.ExchangeDeclare("payment_processing", ExchangeType.Direct, true);
    channel.ExchangeDeclare("payment_results", ExchangeType.Topic, true);
    
    channel.QueueDeclare("payment_queue", true, false, false, null);
    channel.QueueDeclare("high_priority_payments", true, false, false, null);
    
    channel.QueueDeclare("payment_dlq", true, false, false, null);
    
    channel.QueueBind("payment_queue", "payment_processing", "standard");
    channel.QueueBind("high_priority_payments", "payment_processing", "high_priority");
    
    logger.LogInformation("💳 Infraestrutura de pagamento configurada");
}

static async Task ProcessPayment(BasicDeliverEventArgs eventArgs, IModel channel, ILogger logger, 
    string serviceId, string queueType)
{
    var body = eventArgs.Body.ToArray();
    var json = Encoding.UTF8.GetString(body);
    
    try
    {
        var order = OrderModel.FromJson(json);
        if (order == null)
        {
            logger.LogError("❌ [{ServiceId}] Não foi possível deserializar o pedido", serviceId);
            channel.BasicNack(eventArgs.DeliveryTag, false, false);
            return;
        }

        
        logger.LogInformation("💳 [{ServiceId}] [{QueueType}] Processando pagamento:", serviceId, queueType);
        logger.LogInformation("    🛒 Pedido: {OrderId}", order.OrderId);
        logger.LogInformation("    💰 Valor: R$ {Amount:F2}", order.TotalAmount);
        logger.LogInformation("    👤 Cliente: {CustomerEmail}", order.CustomerEmail);

        var processingTime = queueType == "HIGH_PRIORITY" ? 2000 : 4000;
        logger.LogInformation("⚙️  [{ServiceId}] Processando por {Seconds}s...", serviceId, processingTime / 1000);
        
        await Task.Delay(processingTime);

        var success = SimulatePaymentResult(order.TotalAmount);
        
        if (success)
        {
            order.Status = OrderStatus.PaymentConfirmed;
            logger.LogInformation("✅ [{ServiceId}] Pagamento aprovado para pedido {OrderId}!", serviceId, order.OrderId);
            
            await PublishPaymentResult(channel, order, "approved", logger);
        }
        else
        {
            order.Status = OrderStatus.PaymentFailed;
            logger.LogWarning("❌ [{ServiceId}] Pagamento rejeitado para pedido {OrderId}", serviceId, order.OrderId);
            
            await PublishPaymentResult(channel, order, "rejected", logger);
        }

        channel.BasicAck(eventArgs.DeliveryTag, false);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "❌ [{ServiceId}] Erro ao processar pagamento", serviceId);
        
        var retryCount = GetRetryCount(eventArgs.BasicProperties);
        if (retryCount >= 3)
        {
            logger.LogWarning("💀 [{ServiceId}] Enviando para Dead Letter Queue após 3 tentativas", serviceId);
            channel.BasicNack(eventArgs.DeliveryTag, false, false);
        }
        else
        {
            logger.LogInformation("🔄 [{ServiceId}] Reenviando para retry (tentativa {Retry})", serviceId, retryCount + 1);
            channel.BasicNack(eventArgs.DeliveryTag, false, true);
        }
    }
}

static bool SimulatePaymentResult(decimal amount)
{
    var random = new Random();
    
    var successRate = amount switch
    {
        > 1000 => 0.95,
        > 100 => 0.90,
        _ => 0.85
    };
    
    return random.NextDouble() < successRate;
}

static Task PublishPaymentResult(IModel channel, OrderModel order, string result, ILogger logger)
{
    var paymentEvent = new
    {
        EventId = Guid.NewGuid(),
        EventType = "PaymentProcessed",
        Timestamp = DateTime.UtcNow,
        OrderId = order.OrderId,
        CustomerId = order.CustomerId,
        Amount = order.TotalAmount,
        Result = result,
        PaymentMethod = "credit_card", // Simulado
        TransactionId = Guid.NewGuid().ToString("N")[..12]
    };
    
    var body = Encoding.UTF8.GetBytes(
        System.Text.Json.JsonSerializer.Serialize(paymentEvent, new System.Text.Json.JsonSerializerOptions 
        { 
            WriteIndented = true 
        }));
    
    var routingKey = $"payment.{result}";
    
    channel.BasicPublish(
        exchange: "payment_results",
        routingKey: routingKey,
        basicProperties: null,
        body: body);
    
    logger.LogInformation("📊 Evento de pagamento publicado: {RoutingKey}", routingKey);
    return Task.CompletedTask;
}

static int GetRetryCount(IBasicProperties? properties)
{
    if (properties?.Headers?.ContainsKey("x-retry-count") == true)
    {
        return (int)properties.Headers["x-retry-count"];
    }
    return 0;
}
