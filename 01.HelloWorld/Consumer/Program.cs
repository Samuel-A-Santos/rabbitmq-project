using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared;

Console.WriteLine("🚀 RabbitMQ Tutorial #1 - Hello World Consumer");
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

    const string queueName = "hello";
    channel.QueueDeclare(
        queue: queueName,
        durable: false,
        exclusive: false,
        autoDelete: false,
        arguments: null);

    logger.LogInformation("📦 Fila '{QueueName}' declarada com sucesso!", queueName);

    var consumer = new EventingBasicConsumer(channel);
    
    consumer.Received += (model, eventArgs) =>
    {
        var body = eventArgs.Body.ToArray();
        var message = Encoding.UTF8.GetString(body);
        
        logger.LogInformation("📨 Mensagem recebida: '{Message}'", message);
        
        Thread.Sleep(1000);
        
        logger.LogInformation("✅ Mensagem processada com sucesso!");
    };

    channel.BasicConsume(
        queue: queueName,
        autoAck: true,
        consumer: consumer);

    logger.LogInformation("🔄 Aguardando mensagens na fila '{QueueName}'...", queueName);
    Console.WriteLine("👀 Aguardando mensagens... (Pressione Ctrl+C para sair)");
    Console.WriteLine();

    var cancellationToken = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cancellationToken.Cancel();
        logger.LogInformation("🛑 Parando o consumidor...");
    };

    while (!cancellationToken.Token.IsCancellationRequested)
    {
        Thread.Sleep(100);
    }
}
catch (Exception ex)
{
    logger.LogError(ex, "❌ Erro no consumidor");
    Console.WriteLine("🔧 Certifique-se de que o RabbitMQ está rodando:");
    Console.WriteLine("   docker-compose up -d");
    Environment.Exit(1);
}

Console.WriteLine("👋 Consumer finalizado!");
