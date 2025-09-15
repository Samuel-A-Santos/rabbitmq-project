using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using Shared;

Console.WriteLine("🚀 RabbitMQ Tutorial #2 - Work Queues Producer");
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

    logger.LogInformation("📦 Fila durável '{QueueName}' declarada!", queueName);

    var tasks = new[]
    {
        "Processar pedido #1001",
        "Enviar email de confirmação para cliente@email.com",
        "Gerar relatório mensal de vendas",
        "Processar pagamento PIX de R$ 150,00",
        "Atualizar estoque do produto ABC123",
        "Processar pedido #1002 (produto pesado - demora 10s)",
        "Enviar SMS de confirmação para +55 11 99999-9999",
        "Backup da base de dados",
        "Processar devolução do pedido #999",
        "Calcular frete para CEP 01310-100"
    };

    var properties = channel.CreateBasicProperties();
    properties.Persistent = true;

    Console.WriteLine($"📤 Enviando {tasks.Length} tarefas para a fila...\n");

    for (int i = 0; i < tasks.Length; i++)
    {
        var task = tasks[i];
        
        var dots = new string('.', (i % 5) + 1);
        var message = $"{task}{dots}";
        
        var body = Encoding.UTF8.GetBytes(message);

        channel.BasicPublish(
            exchange: "",
            routingKey: queueName,
            basicProperties: properties,
            body: body);

        logger.LogInformation("✅ [{TaskNumber:D2}] Tarefa enviada: {Task}", i + 1, task);
        
        await Task.Delay(500);
    }

    Console.WriteLine();
    logger.LogInformation("🎉 Todas as {TaskCount} tarefas foram enviadas!", tasks.Length);
    Console.WriteLine();
    Console.WriteLine("💡 Para testar distribuição de carga, execute múltiplos workers:");
    Console.WriteLine("   Terminal 1: dotnet run --project 02.WorkQueues/Worker");
    Console.WriteLine("   Terminal 2: dotnet run --project 02.WorkQueues/Worker");
    Console.WriteLine("   Terminal 3: dotnet run --project 02.WorkQueues/Worker");
}
catch (Exception ex)
{
    logger.LogError(ex, "❌ Erro ao enviar tarefas");
    Console.WriteLine("🔧 Certifique-se de que o RabbitMQ está rodando:");
    Console.WriteLine("   docker-compose up -d");
    Environment.Exit(1);
}

Console.WriteLine("\n👋 Pressione qualquer tecla para sair...");
Console.ReadKey();
