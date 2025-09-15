using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using Shared;

namespace EmailPublisher;

class Program
{
    static async Task Main(string[] args)
    {

        Console.WriteLine("🚀 Email Publisher - Gerador de Emails");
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

    channel.ExchangeDeclare("general_notifications", ExchangeType.Fanout, true);
    channel.ExchangeDeclare("ecommerce_events", ExchangeType.Topic, true);
    channel.ExchangeDeclare("payment_results", ExchangeType.Topic, true);

    Console.WriteLine("📧 Escolha o tipo de email para enviar:");
    Console.WriteLine("1. Notificação Geral");
    Console.WriteLine("2. Confirmação de Pedido");
    Console.WriteLine("3. Pagamento Aprovado");
    Console.WriteLine("4. Pagamento Rejeitado");
    Console.WriteLine("5. Enviar Todos os Tipos (Demo)");
    Console.WriteLine("0. Sair");
    Console.WriteLine();

    while (true)
    {
        Console.Write("Digite sua escolha (0-5): ");
        var choice = Console.ReadLine();

        switch (choice)
        {
            case "1":
                await SendGeneralNotification(channel, logger);
                break;
            case "2":
                await SendOrderConfirmation(channel, logger);
                break;
            case "3":
                await SendPaymentApproved(channel, logger);
                break;
            case "4":
                await SendPaymentRejected(channel, logger);
                break;
            case "5":
                await SendAllTypes(channel, logger);
                break;
            case "0":
                logger.LogInformation("👋 Saindo...");
                return;
            default:
                Console.WriteLine("❌ Opção inválida!");
                continue;
        }

        Console.WriteLine();
        Console.WriteLine("💡 Verifique o EmailService para ver o email sendo processado!");
        Console.WriteLine();
    }
}
catch (Exception ex)
{
    logger.LogError(ex, "❌ Erro no Email Publisher");
    Console.WriteLine("🔧 Certifique-se de que o RabbitMQ está rodando:");
    Console.WriteLine("   docker-compose up -d");
    Environment.Exit(1);
}

static Task SendGeneralNotification(IModel channel, ILogger logger)
{
    var notification = new
    {
        Type = "GENERAL_NOTIFICATION",
        Title = "🎉 Promoção Especial!",
        Message = "Aproveite 50% OFF em todos os produtos até o final da semana!",
        Timestamp = DateTime.UtcNow
    };

    var body = Encoding.UTF8.GetBytes(
        System.Text.Json.JsonSerializer.Serialize(notification, new System.Text.Json.JsonSerializerOptions 
        { 
            WriteIndented = true 
        }));

    channel.BasicPublish(
        exchange: "general_notifications",
        routingKey: "",
        basicProperties: null,
        body: body);

    logger.LogInformation("📧 Notificação geral enviada: {Title}", notification.Title);
    return Task.CompletedTask;
}

static Task SendOrderConfirmation(IModel channel, ILogger logger)
{
    var orderEvent = new
    {
        EventType = "OrderCreated",
        OrderId = $"ORD{DateTime.Now:yyyyMMdd}{Random.Shared.Next(1000, 9999)}",
        CustomerId = "CUST123",
        TotalAmount = 299.90m,
        ItemCount = 3,
        Timestamp = DateTime.UtcNow
    };

    var body = Encoding.UTF8.GetBytes(
        System.Text.Json.JsonSerializer.Serialize(orderEvent, new System.Text.Json.JsonSerializerOptions 
        { 
            WriteIndented = true 
        }));

    channel.BasicPublish(
        exchange: "ecommerce_events",
        routingKey: "ecommerce.order.created",
        basicProperties: null,
        body: body);

    logger.LogInformation("🛒 Confirmação de pedido enviada: {OrderId}", orderEvent.OrderId);
    return Task.CompletedTask;
}

static Task SendPaymentApproved(IModel channel, ILogger logger)
{
    var paymentEvent = new
    {
        EventType = "PaymentProcessed",
        OrderId = $"ORD{DateTime.Now:yyyyMMdd}{Random.Shared.Next(1000, 9999)}",
        Amount = 149.90m,
        Result = "approved",
        TransactionId = Guid.NewGuid().ToString("N")[..12],
        Timestamp = DateTime.UtcNow
    };

    var body = Encoding.UTF8.GetBytes(
        System.Text.Json.JsonSerializer.Serialize(paymentEvent, new System.Text.Json.JsonSerializerOptions 
        { 
            WriteIndented = true 
        }));

    channel.BasicPublish(
        exchange: "payment_results",
        routingKey: "payment.approved",
        basicProperties: null,
        body: body);

    logger.LogInformation("💳 ✅ Pagamento aprovado enviado: {OrderId}", paymentEvent.OrderId);
    return Task.CompletedTask;
}

static Task SendPaymentRejected(IModel channel, ILogger logger)
{
    var paymentEvent = new
    {
        EventType = "PaymentProcessed",
        OrderId = $"ORD{DateTime.Now:yyyyMMdd}{Random.Shared.Next(1000, 9999)}",
        Amount = 89.90m,
        Result = "rejected",
        TransactionId = Guid.NewGuid().ToString("N")[..12],
        Timestamp = DateTime.UtcNow
    };

    var body = Encoding.UTF8.GetBytes(
        System.Text.Json.JsonSerializer.Serialize(paymentEvent, new System.Text.Json.JsonSerializerOptions 
        { 
            WriteIndented = true 
        }));

    channel.BasicPublish(
        exchange: "payment_results",
        routingKey: "payment.rejected",
        basicProperties: null,
        body: body);

    logger.LogInformation("💳 ❌ Pagamento rejeitado enviado: {OrderId}", paymentEvent.OrderId);
    return Task.CompletedTask;
}

static async Task SendAllTypes(IModel channel, ILogger logger)
{
    logger.LogInformation("🚀 Enviando demo com todos os tipos de email...");
    
    await SendGeneralNotification(channel, logger);
    await Task.Delay(1000);
    
    await SendOrderConfirmation(channel, logger);
    await Task.Delay(1000);
    
    await SendPaymentApproved(channel, logger);
    await Task.Delay(1000);
    
    await SendPaymentRejected(channel, logger);
    
    logger.LogInformation("✅ Demo completa enviada!");
}
}
}
