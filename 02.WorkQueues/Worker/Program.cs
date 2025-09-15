using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared;


var workerId = Environment.GetEnvironmentVariable("WORKER_ID") ?? 
               $"Worker-{Random.Shared.Next(1000, 9999)}";

Console.WriteLine($"🚀 RabbitMQ Tutorial #2 - Work Queues {workerId}");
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

    const string queueName = "task_queue";
    channel.QueueDeclare(
        queue: queueName,
        durable: true,
        exclusive: false,
        autoDelete: false,
        arguments: null);

    channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

    logger.LogInformation("📦 Conectado à fila '{QueueName}' - {WorkerId}", queueName, workerId);

    var consumer = new EventingBasicConsumer(channel);
    
    consumer.Received += async (model, eventArgs) =>
    {
        var body = eventArgs.Body.ToArray();
        var message = Encoding.UTF8.GetString(body);
        
        logger.LogInformation("📨 [{WorkerId}] Recebeu tarefa: '{Message}'", workerId, message);

        try
        {
            var dots = message.Count(c => c == '.');
            var processingTime = dots * 1000; // 1 segundo por ponto
            
            logger.LogInformation("⚙️  [{WorkerId}] Processando por {Seconds}s...", workerId, processingTime / 1000);
            
            await Task.Delay(processingTime);
            
            if (Random.Shared.NextDouble() < 0.05)
            {
                throw new Exception("Erro simulado no processamento");
            }
            
            logger.LogInformation("✅ [{WorkerId}] Tarefa concluída: '{Message}'", workerId, message);
            
            channel.BasicAck(deliveryTag: eventArgs.DeliveryTag, multiple: false);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "❌ [{WorkerId}] Erro ao processar tarefa: '{Message}'", workerId, message);
            
            channel.BasicNack(deliveryTag: eventArgs.DeliveryTag, multiple: false, requeue: true);
        }
    };

    channel.BasicConsume(
        queue: queueName,
        autoAck: false,  // Acknowledgment manual
        consumer: consumer);

    logger.LogInformation("🔄 [{WorkerId}] Aguardando tarefas...", workerId);
    Console.WriteLine($"👀 {workerId} está pronto para trabalhar! (Pressione Ctrl+C para parar)");
    Console.WriteLine();

    var cancellationToken = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cancellationToken.Cancel();
        logger.LogInformation("🛑 [{WorkerId}] Parando worker...", workerId);
    };

    while (!cancellationToken.Token.IsCancellationRequested)
    {
        await Task.Delay(100);
    }
}
catch (Exception ex)
{
    logger.LogError(ex, "❌ [{WorkerId}] Erro no worker", workerId);
    Console.WriteLine("🔧 Certifique-se de que o RabbitMQ está rodando:");
    Console.WriteLine("   docker-compose up -d");
    Environment.Exit(1);
}

logger.LogInformation("👋 [{WorkerId}] Worker finalizado!", workerId);
