using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using Shared;


Console.WriteLine("🚀 RabbitMQ Tutorial #5 - Topics Publisher");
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

    const string exchangeName = "topic_events";
    channel.ExchangeDeclare(
        exchange: exchangeName,
        type: ExchangeType.Topic,   // Topic: routing com patterns
        durable: true,
        autoDelete: false,
        arguments: null);

    logger.LogInformation("📡 Exchange '{ExchangeName}' (topic) declarado!", exchangeName);

    var events = new[]
    {
        new { RoutingKey = "br.payment.success", Message = "Pagamento de R$ 299,90 aprovado via PIX" },
        new { RoutingKey = "br.payment.failed", Message = "Pagamento de R$ 150,00 rejeitado - cartão inválido" },
        new { RoutingKey = "br.order.created", Message = "Novo pedido #1001 criado - 3 itens" },
        new { RoutingKey = "br.order.shipped", Message = "Pedido #998 enviado via Correios" },
        new { RoutingKey = "br.inventory.low", Message = "Estoque baixo: Produto ABC123 - 5 unidades restantes" },
        new { RoutingKey = "br.inventory.out", Message = "Produto XYZ789 fora de estoque" },
        new { RoutingKey = "us.payment.success", Message = "Payment of $49.99 approved via Credit Card" },
        new { RoutingKey = "us.order.created", Message = "New order #2001 created - 1 item" },
        new { RoutingKey = "us.shipping.delay", Message = "Order #1995 shipping delayed due to weather" },
        new { RoutingKey = "eu.payment.success", Message = "Payment of €75.50 approved via PayPal" },
        new { RoutingKey = "eu.order.cancelled", Message = "Order #1800 cancelled by customer" },
        new { RoutingKey = "eu.user.registered", Message = "Novo usuário registrado: john.doe@email.eu" },
        new { RoutingKey = "br.user.login", Message = "Usuário admin@loja.com.br fez login" },
        new { RoutingKey = "us.user.logout", Message = "User customer@shop.com logged out" },
        new { RoutingKey = "br.system.error", Message = "Erro de conexão com gateway de pagamento" },
        new { RoutingKey = "eu.system.maintenance", Message = "Scheduled maintenance starting in 30 minutes" }
    };

    Console.WriteLine($"📤 Publicando {events.Length} eventos com routing keys hierárquicas...\n");

    for (int i = 0; i < events.Length; i++)
    {
        var eventData = events[i];
        
        var eventPayload = new
        {
            Id = Guid.NewGuid(),
            Timestamp = DateTime.UtcNow,
            RoutingKey = eventData.RoutingKey,
            Message = eventData.Message,
            Region = eventData.RoutingKey.Split('.')[0],
            Service = eventData.RoutingKey.Split('.')[1],
            Type = eventData.RoutingKey.Split('.')[2],
            Metadata = new
            {
                Source = "ECommerceSystem",
                Version = "1.0",
                Environment = "production"
            }
        };

        var body = Encoding.UTF8.GetBytes(
            System.Text.Json.JsonSerializer.Serialize(eventPayload, new System.Text.Json.JsonSerializerOptions 
            { 
                WriteIndented = true 
            })
        );

        channel.BasicPublish(
            exchange: exchangeName,
            routingKey: eventData.RoutingKey,   // Routing key hierárquica
            basicProperties: null,
            body: body);

        var emoji = GetServiceEmoji(eventPayload.Service);
        logger.LogInformation("✅ [{EventNumber:D2}] {Emoji} {RoutingKey}: {Message}", 
            i + 1, emoji, eventData.RoutingKey, eventData.Message);
        
        await Task.Delay(700);
    }

    Console.WriteLine();
    logger.LogInformation("🎉 Todos os {EventCount} eventos foram publicados!", events.Length);
    Console.WriteLine();
    Console.WriteLine("💡 Para receber eventos específicos, execute subscribers com diferentes patterns:");
    Console.WriteLine("   Terminal 1: dotnet run --project 05.Topics/Subscriber \"br.*\"           # Todos eventos do Brasil");
    Console.WriteLine("   Terminal 2: dotnet run --project 05.Topics/Subscriber \"*.payment.*\"     # Todos pagamentos");
    Console.WriteLine("   Terminal 3: dotnet run --project 05.Topics/Subscriber \"*.order.created\" # Apenas pedidos criados");
    Console.WriteLine("   Terminal 4: dotnet run --project 05.Topics/Subscriber \"us.#\"            # Todos eventos dos EUA");
    Console.WriteLine("   Terminal 5: dotnet run --project 05.Topics/Subscriber \"#.error\"         # Todos erros");
}
catch (Exception ex)
{
    logger.LogError(ex, "❌ Erro ao publicar eventos");
    Console.WriteLine("🔧 Certifique-se de que o RabbitMQ está rodando:");
    Console.WriteLine("   docker-compose up -d");
    Environment.Exit(1);
}

Console.WriteLine("\n👋 Pressione qualquer tecla para sair...");
Console.ReadKey();

static string GetServiceEmoji(string service)
{
    return service switch
    {
        "payment" => "💳",
        "order" => "📦",
        "inventory" => "📊",
        "shipping" => "🚚",
        "user" => "👤",
        "system" => "⚙️",
        _ => "📌"
    };
}
