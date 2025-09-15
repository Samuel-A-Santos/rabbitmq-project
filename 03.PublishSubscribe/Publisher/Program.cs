using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using Shared;


Console.WriteLine("🚀 RabbitMQ Tutorial #3 - Publish/Subscribe Publisher");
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
        type: ExchangeType.Fanout,  // Fanout: envia para todas as filas vinculadas
        durable: true,              // Exchange sobrevive a reinicializações
        autoDelete: false,
        arguments: null);

    logger.LogInformation("📡 Exchange '{ExchangeName}' (fanout) declarado!", exchangeName);

    var notifications = new[]
    {
        "🎉 Nova promoção: 50% OFF em todos os produtos!",
        "📦 Seu pedido #1234 foi enviado!",
        "💳 Novo método de pagamento PIX disponível!",
        "🚚 Frete grátis para compras acima de R$ 100!",
        "⭐ Avalie sua última compra e ganhe pontos!",
        "🎂 Feliz aniversário! Você ganhou um cupom de desconto!",
        "📱 Novo app mobile disponível na App Store!",
        "🔔 Lembrete: Você tem itens salvos no carrinho!",
        "🎁 Oferta especial por tempo limitado!",
        "💰 Cashback de 10% nas compras desta semana!"
    };

    Console.WriteLine($"📤 Publicando {notifications.Length} notificações...\n");

    for (int i = 0; i < notifications.Length; i++)
    {
        var notification = notifications[i];
        
        var notificationData = new
        {
            Id = Guid.NewGuid(),
            Message = notification,
            Type = GetNotificationType(notification),
            Timestamp = DateTime.UtcNow,
            Priority = GetPriority(notification)
        };

        var body = Encoding.UTF8.GetBytes(
            System.Text.Json.JsonSerializer.Serialize(notificationData, new System.Text.Json.JsonSerializerOptions 
            { 
                WriteIndented = true 
            })
        );

        channel.BasicPublish(
            exchange: exchangeName,
            routingKey: "",     // Ignorado em fanout exchanges
            basicProperties: null,
            body: body);

        logger.LogInformation("✅ [{NotificationNumber:D2}] Notificação publicada: {Message}", 
            i + 1, notification);
        
        await Task.Delay(800); // Pausa para visualizar melhor
    }

    Console.WriteLine();
    logger.LogInformation("🎉 Todas as {NotificationCount} notificações foram publicadas!", notifications.Length);
    Console.WriteLine();
    Console.WriteLine("💡 Para receber as notificações, execute múltiplos subscribers:");
    Console.WriteLine("   Terminal 1: dotnet run --project 03.PublishSubscribe/Subscriber (Email Service)");
    Console.WriteLine("   Terminal 2: dotnet run --project 03.PublishSubscribe/Subscriber (SMS Service)");
    Console.WriteLine("   Terminal 3: dotnet run --project 03.PublishSubscribe/Subscriber (Push Service)");
}
catch (Exception ex)
{
    logger.LogError(ex, "❌ Erro ao publicar notificações");
    Console.WriteLine("🔧 Certifique-se de que o RabbitMQ está rodando:");
    Console.WriteLine("   docker-compose up -d");
    Environment.Exit(1);
}

Console.WriteLine("\n👋 Pressione qualquer tecla para sair...");
Console.ReadKey();

static string GetNotificationType(string message)
{
    return message switch
    {
        var m when m.Contains("pedido") => "ORDER_UPDATE",
        var m when m.Contains("promoção") || m.Contains("desconto") => "PROMOTION",
        var m when m.Contains("pagamento") => "PAYMENT",
        var m when m.Contains("aniversário") => "BIRTHDAY",
        var m when m.Contains("app") => "APP_UPDATE",
        var m when m.Contains("carrinho") => "CART_REMINDER",
        _ => "GENERAL"
    };
}

static int GetPriority(string message)
{
    return message switch
    {
        var m when m.Contains("lembrete") => 1,      // Baixa
        var m when m.Contains("app") => 2,           // Média
        var m when m.Contains("pedido") => 3,        // Alta
        var m when m.Contains("pagamento") => 4,     // Muito alta
        _ => 2  // Média por padrão
    };
}
