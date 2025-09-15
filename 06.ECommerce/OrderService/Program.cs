using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using Shared;
using Shared.Models;


Console.WriteLine("🚀 RabbitMQ E-Commerce - Order Service");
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

    SetupExchanges(channel, logger);

    var orders = GenerateOrders();
    
    Console.WriteLine($"📤 Processando {orders.Count} pedidos...\n");

    for (int i = 0; i < orders.Count; i++)
    {
        var order = orders[i];
        
        logger.LogInformation("🛒 [{OrderNumber:D2}] Processando pedido {OrderId}", i + 1, order.OrderId);
        logger.LogInformation("    👤 Cliente: {CustomerId} ({CustomerEmail})", order.CustomerId, order.CustomerEmail);
        logger.LogInformation("    💰 Valor: R$ {TotalAmount:F2}", order.TotalAmount);
        logger.LogInformation("    📦 Itens: {ItemCount}", order.Items.Count);

        await SendToPaymentProcessing(channel, order, logger);
        
        await PublishOrderCreatedEvent(channel, order, logger);
        
        await SendGeneralNotification(channel, order, logger);
        
        logger.LogInformation("✅ Pedido {OrderId} enviado para processamento!", order.OrderId);
        Console.WriteLine();
        
        await Task.Delay(2000); // Pausa para visualizar
    }

    logger.LogInformation("🎉 Todos os {OrderCount} pedidos foram processados!", orders.Count);
    Console.WriteLine();
    Console.WriteLine("💡 Para ver o processamento completo, execute os serviços:");
    Console.WriteLine("   Terminal 1: dotnet run --project 06.ECommerce/PaymentService");
    Console.WriteLine("   Terminal 2: dotnet run --project 06.ECommerce/NotificationService");
    Console.WriteLine("   Terminal 3: dotnet run --project 05.Topics/Subscriber \"ecommerce.order.*\"");
}
catch (Exception ex)
{
    logger.LogError(ex, "❌ Erro no Order Service");
    Console.WriteLine("🔧 Certifique-se de que o RabbitMQ está rodando:");
    Console.WriteLine("   docker-compose up -d");
    Environment.Exit(1);
}

Console.WriteLine("\n👋 Pressione qualquer tecla para sair...");
Console.ReadKey();

static void SetupExchanges(IModel channel, ILogger logger)
{
    channel.ExchangeDeclare("payment_processing", ExchangeType.Direct, true);
    
    channel.ExchangeDeclare("ecommerce_events", ExchangeType.Topic, true);
    
    channel.ExchangeDeclare("general_notifications", ExchangeType.Fanout, true);
    
    channel.QueueDeclare("payment_queue", true, false, false, null);
    channel.QueueDeclare("high_priority_payments", true, false, false, null);
    
    logger.LogInformation("📡 Exchanges e filas configurados com sucesso!");
}

static Task SendToPaymentProcessing(IModel channel, OrderModel order, ILogger logger)
{
    var properties = channel.CreateBasicProperties();
    properties.Persistent = true;
    properties.Priority = (byte)(order.TotalAmount > 500 ? 5 : 1); // Prioridade baseada no valor
    
    var body = Encoding.UTF8.GetBytes(order.ToJson());
    
    var routingKey = order.TotalAmount > 500 ? "high_priority" : "standard";
    var queueName = order.TotalAmount > 500 ? "high_priority_payments" : "payment_queue";
    
    channel.BasicPublish(
        exchange: "payment_processing",
        routingKey: routingKey,
        basicProperties: properties,
        body: body);
    
    logger.LogInformation("💳 Enviado para processamento de pagamento: fila '{QueueName}'", queueName);
    return Task.CompletedTask;
}

static Task PublishOrderCreatedEvent(IModel channel, OrderModel order, ILogger logger)
{
    var eventData = new
    {
        EventId = Guid.NewGuid(),
        EventType = "OrderCreated",
        Timestamp = DateTime.UtcNow,
        OrderId = order.OrderId,
        CustomerId = order.CustomerId,
        TotalAmount = order.TotalAmount,
        ItemCount = order.Items.Count,
        Region = "br" // Assumindo Brasil
    };
    
    var body = Encoding.UTF8.GetBytes(
        System.Text.Json.JsonSerializer.Serialize(eventData, new System.Text.Json.JsonSerializerOptions 
        { 
            WriteIndented = true 
        }));
    
    var routingKey = "ecommerce.order.created";
    
    channel.BasicPublish(
        exchange: "ecommerce_events",
        routingKey: routingKey,
        basicProperties: null,
        body: body);
    
    logger.LogInformation("📊 Evento publicado: {RoutingKey}", routingKey);
    return Task.CompletedTask;
}

static Task SendGeneralNotification(IModel channel, OrderModel order, ILogger logger)
{
    var notification = new
    {
        Type = "ORDER_NOTIFICATION",
        Title = "Novo Pedido Recebido! 🛒",
        Message = $"Pedido {order.OrderId} de R$ {order.TotalAmount:F2} foi criado para {order.CustomerEmail}",
        Timestamp = DateTime.UtcNow,
        OrderId = order.OrderId,
        Amount = order.TotalAmount
    };
    
    var body = Encoding.UTF8.GetBytes(
        System.Text.Json.JsonSerializer.Serialize(notification, new System.Text.Json.JsonSerializerOptions 
        { 
            WriteIndented = true 
        }));
    
    channel.BasicPublish(
        exchange: "general_notifications",
        routingKey: "", // Ignorado em fanout
        basicProperties: null,
        body: body);
    
    logger.LogInformation("🔔 Notificação geral enviada");
    return Task.CompletedTask;
}

static List<OrderModel> GenerateOrders()
{
    var customers = new[]
    {
        ("CUST001", "joao.silva@email.com"),
        ("CUST002", "maria.santos@gmail.com"),
        ("CUST003", "pedro.oliveira@yahoo.com"),
        ("CUST004", "ana.costa@hotmail.com"),
        ("CUST005", "carlos.ferreira@email.com")
    };
    
    var products = new[]
    {
        ("PROD001", "Smartphone Samsung Galaxy", 899.00m),
        ("PROD002", "Notebook Dell Inspiron", 2499.00m),
        ("PROD003", "Fone de Ouvido Bluetooth", 199.00m),
        ("PROD004", "Mouse Gaming RGB", 89.90m),
        ("PROD005", "Teclado Mecânico", 299.90m),
        ("PROD006", "Monitor 24'' Full HD", 599.00m),
        ("PROD007", "Cabo USB-C", 29.90m),
        ("PROD008", "Power Bank 10000mAh", 79.90m)
    };
    
    var orders = new List<OrderModel>();
    var random = new Random();
    
    for (int i = 1; i <= 8; i++)
    {
        var customer = customers[random.Next(customers.Length)];
        var order = new OrderModel
        {
            OrderId = $"ORD{DateTime.Now:yyyyMMdd}{i:D3}",
            CustomerId = customer.Item1,
            CustomerEmail = customer.Item2
        };
        
        var itemCount = random.Next(1, 4);
        for (int j = 0; j < itemCount; j++)
        {
            var product = products[random.Next(products.Length)];
            var quantity = random.Next(1, 3);
            
            if (order.Items.Any(item => item.ProductId == product.Item1))
                continue;
                
            order.Items.Add(new OrderItem
            {
                ProductId = product.Item1,
                ProductName = product.Item2,
                Quantity = quantity,
                Price = product.Item3
            });
        }
        
        order.TotalAmount = order.Items.Sum(item => item.Price * item.Quantity);
        orders.Add(order);
    }
    
    return orders;
}
