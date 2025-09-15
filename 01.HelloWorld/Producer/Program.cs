using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using Shared;

Console.WriteLine("🚀 RabbitMQ Tutorial #1 - Hello World Producer");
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

    const string message = "Hello, RabbitMQ! Esta é minha primeira mensagem! 🎉";
    var body = Encoding.UTF8.GetBytes(message);

    channel.BasicPublish(
        exchange: "",
        routingKey: queueName,
        basicProperties: null,
        body: body);

    logger.LogInformation("✅ Mensagem enviada: '{Message}'", message);
    logger.LogInformation("📍 Fila de destino: {QueueName}", queueName);
    
    Console.WriteLine();
    Console.WriteLine("✨ Mensagem enviada com sucesso!");
    Console.WriteLine("💡 Execute agora o Consumer para receber a mensagem:");
    Console.WriteLine("   dotnet run --project 01.HelloWorld/Consumer");
}
catch (Exception ex)
{
    logger.LogError(ex, "❌ Erro ao enviar mensagem");
    Console.WriteLine("🔧 Certifique-se de que o RabbitMQ está rodando:");
    Console.WriteLine("   docker-compose up -d");
    Environment.Exit(1);
}

Console.WriteLine("\n👋 Pressione qualquer tecla para sair...");
Console.ReadKey();
