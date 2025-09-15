using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared;


var bindingKeys = args.Length > 0 ? args : new[] { "#" }; // # = todos os eventos

Console.WriteLine("🚀 RabbitMQ Tutorial #5 - Topics Subscriber");
Console.WriteLine($"🎯 Patterns de escuta: {string.Join(", ", bindingKeys)}");
Console.WriteLine(new string('=', 70));
Console.WriteLine("💡 Wildcards:");
Console.WriteLine("   * (asterisco) = exatamente uma palavra");
Console.WriteLine("   # (hash) = zero ou mais palavras");
Console.WriteLine(new string('=', 70));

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
        type: ExchangeType.Topic,
        durable: true,
        autoDelete: false,
        arguments: null);

    var queueDeclareResult = channel.QueueDeclare(
        queue: "",
        durable: false,
        exclusive: true,
        autoDelete: true,
        arguments: null);

    var queueName = queueDeclareResult.QueueName;

    foreach (var bindingKey in bindingKeys)
    {
        channel.QueueBind(
            queue: queueName,
            exchange: exchangeName,
            routingKey: bindingKey);    // Pattern de binding
        
        logger.LogInformation("🔗 Fila vinculada ao pattern: '{Pattern}'", bindingKey);
    }

    logger.LogInformation("📦 Fila '{QueueName}' criada e configurada!", queueName);

    var eventCount = 0;
    var consumer = new EventingBasicConsumer(channel);
    
    consumer.Received += async (model, eventArgs) =>
    {
        var body = eventArgs.Body.ToArray();
        var json = Encoding.UTF8.GetString(body);
        var routingKey = eventArgs.RoutingKey;
        
        try
        {
            eventCount++;
            var eventData = JsonSerializer.Deserialize<JsonElement>(json);
            var message = eventData.GetProperty("Message").GetString();
            var timestamp = eventData.GetProperty("Timestamp").GetDateTime();
            var region = eventData.GetProperty("Region").GetString();
            var service = eventData.GetProperty("Service").GetString();
            var type = eventData.GetProperty("Type").GetString();

            var emoji = GetServiceEmoji(service ?? "");
            var regionFlag = GetRegionFlag(region ?? "");
            
            logger.LogInformation("📨 [{EventCount:D3}] Evento recebido via pattern matching:", eventCount);
            logger.LogInformation("    🔑 Routing Key: {RoutingKey}", routingKey);
            logger.LogInformation("    {Flag} {Emoji} [{Region}.{Service}.{Type}]", regionFlag, emoji, region, service, type);
            logger.LogInformation("    💬 {Message}", message);
            logger.LogInformation("    🕐 {Timestamp:yyyy-MM-dd HH:mm:ss} UTC", timestamp);

            await ProcessEvent(region ?? "", service ?? "", type ?? "", message ?? "", logger);
            
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "❌ Erro ao processar evento");
        }
        
        Console.WriteLine(); // Separador entre eventos
    };

    channel.BasicConsume(
        queue: queueName,
        autoAck: true,
        consumer: consumer);

    var patternsDisplay = string.Join(", ", bindingKeys.Select(k => $"'{k}'"));
    logger.LogInformation("🔄 Aguardando eventos que correspondam aos patterns: {Patterns}", patternsDisplay);
    Console.WriteLine($"👀 Escutando patterns: {patternsDisplay} (Pressione Ctrl+C para parar)");
    Console.WriteLine();

    var cancellationToken = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cancellationToken.Cancel();
        logger.LogInformation("🛑 Parando subscriber...");
    };

    while (!cancellationToken.Token.IsCancellationRequested)
    {
        await Task.Delay(100);
    }

    logger.LogInformation("📊 Total de eventos processados: {EventCount}", eventCount);
}
catch (Exception ex)
{
    logger.LogError(ex, "❌ Erro no subscriber");
    Console.WriteLine("🔧 Certifique-se de que o RabbitMQ está rodando:");
    Console.WriteLine("   docker-compose up -d");
    Environment.Exit(1);
}

logger.LogInformation("👋 Subscriber finalizado!");

static async Task ProcessEvent(string region, string service, string type, string message, ILogger logger)
{
    var processingActions = new List<string>();
    
    switch (region.ToLower())
    {
        case "br":
            processingActions.Add("🇧🇷 Processamento em português");
            break;
        case "us":
            processingActions.Add("🇺🇸 Processing in English");
            break;
        case "eu":
            processingActions.Add("🇪🇺 Traitement en français");
            break;
    }
    
    switch (service.ToLower())
    {
        case "payment":
            processingActions.Add("💳 Notificar sistema financeiro");
            processingActions.Add("📊 Atualizar métricas de pagamento");
            break;
        case "order":
            processingActions.Add("📦 Atualizar status no sistema de pedidos");
            processingActions.Add("📧 Enviar confirmação para cliente");
            break;
        case "inventory":
            processingActions.Add("📊 Atualizar dashboard de estoque");
            processingActions.Add("🔔 Verificar necessidade de reposição");
            break;
        case "user":
            processingActions.Add("👤 Atualizar log de atividades");
            processingActions.Add("🔐 Verificar políticas de segurança");
            break;
        case "system":
            processingActions.Add("⚙️ Registrar evento do sistema");
            processingActions.Add("📈 Atualizar métricas de saúde");
            break;
    }
    
    switch (type.ToLower())
    {
        case "error":
            processingActions.Add("🚨 Criar ticket de suporte");
            processingActions.Add("📞 Notificar equipe de plantão");
            break;
        case "success":
            processingActions.Add("✅ Registrar sucesso nas métricas");
            break;
        case "failed":
            processingActions.Add("❌ Analisar causa da falha");
            processingActions.Add("🔄 Preparar tentativa de retry");
            break;
    }

    foreach (var action in processingActions)
    {
        logger.LogInformation("    ⚡ {Action}", action);
        await Task.Delay(150); // Simular tempo de processamento
    }
    
    if (processingActions.Count == 0)
    {
        logger.LogInformation("    📄 Processamento padrão executado");
        await Task.Delay(100);
    }
    
    logger.LogInformation("✅ Evento processado com sucesso!");
}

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

static string GetRegionFlag(string region)
{
    return region switch
    {
        "br" => "🇧🇷",
        "us" => "🇺🇸",
        "eu" => "🇪🇺",
        _ => "🌍"
    };
}
