using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared;
using MailKit.Net.Smtp;
using MimeKit;


Console.WriteLine("🚀 RabbitMQ Email Service - Envio Real de Emails");
Console.WriteLine(new string('=', 60));

var serviceProvider = new ServiceCollection()
    .AddLogging(builder => builder
        .AddConsole()
        .SetMinimumLevel(LogLevel.Information))
    .BuildServiceProvider();

var logger = serviceProvider.GetRequiredService<ILogger<Program>>();

var emailConfig = new EmailConfig
{
    SmtpServer = Environment.GetEnvironmentVariable("SMTP_SERVER") ?? "smtp.gmail.com",
    SmtpPort = int.Parse(Environment.GetEnvironmentVariable("SMTP_PORT") ?? "587"),
    Username = Environment.GetEnvironmentVariable("EMAIL_USERNAME") ?? "",
    Password = Environment.GetEnvironmentVariable("EMAIL_PASSWORD") ?? "",
    FromEmail = Environment.GetEnvironmentVariable("FROM_EMAIL") ?? "",
    FromName = Environment.GetEnvironmentVariable("FROM_NAME") ?? "RabbitMQ Tutorial"
};

if (string.IsNullOrEmpty(emailConfig.Username) || string.IsNullOrEmpty(emailConfig.Password))
{
    logger.LogError("❌ Configuração de email não encontrada!");
    Console.WriteLine("📧 Para usar este serviço, configure as variáveis de ambiente:");
    Console.WriteLine("   export EMAIL_USERNAME='seu.email@gmail.com'");
    Console.WriteLine("   export EMAIL_PASSWORD='sua_senha_de_app'");
    Console.WriteLine("   export FROM_EMAIL='seu.email@gmail.com'");
    Console.WriteLine("   export FROM_NAME='Seu Nome'");
    Console.WriteLine("");
    Console.WriteLine("💡 Para Gmail, use senha de app: https://support.google.com/accounts/answer/185833");
    Console.WriteLine("💡 Para outros provedores, ajuste SMTP_SERVER e SMTP_PORT");
    Console.WriteLine("");
    Console.WriteLine("🔄 Executando em modo simulação...");
    emailConfig.SimulationMode = true;
}

try
{
    using var connectionHelper = new ConnectionHelper(
        serviceProvider.GetRequiredService<ILogger<ConnectionHelper>>());
    
    using var channel = connectionHelper.CreateChannel();

    SetupEmailInfrastructure(channel, logger);

    var emailCount = 0;

    var generalConsumer = new EventingBasicConsumer(channel);
    generalConsumer.Received += async (model, eventArgs) =>
    {
        await ProcessGeneralNotification(eventArgs, emailConfig, logger, ++emailCount);
    };

    var orderConsumer = new EventingBasicConsumer(channel);
    orderConsumer.Received += async (model, eventArgs) =>
    {
        await ProcessOrderEvent(eventArgs, emailConfig, logger, ++emailCount);
    };

    var paymentConsumer = new EventingBasicConsumer(channel);
    paymentConsumer.Received += async (model, eventArgs) =>
    {
        await ProcessPaymentEvent(eventArgs, emailConfig, logger, ++emailCount);
    };

    channel.BasicConsume("email_general_queue", true, generalConsumer);
    channel.BasicConsume("email_order_queue", true, orderConsumer);
    channel.BasicConsume("email_payment_queue", true, paymentConsumer);

    logger.LogInformation("📧 Email Service iniciado!");
    logger.LogInformation("🔧 Modo: {Mode}", emailConfig.SimulationMode ? "SIMULAÇÃO" : "REAL");
    Console.WriteLine("👀 Aguardando mensagens para enviar emails... (Pressione Ctrl+C para parar)");
    Console.WriteLine();

    var cancellationToken = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cancellationToken.Cancel();
        logger.LogInformation("🛑 Parando Email Service...");
    };

    var reportTimer = new Timer((_) =>
    {
        logger.LogInformation("📊 Total de emails enviados: {Count}", emailCount);
    }, null, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));

    while (!cancellationToken.Token.IsCancellationRequested)
    {
        await Task.Delay(100);
    }

    reportTimer.Dispose();
    logger.LogInformation("📊 Total final de emails: {Count}", emailCount);
}
catch (Exception ex)
{
    logger.LogError(ex, "❌ Erro no Email Service");
    Console.WriteLine("🔧 Certifique-se de que o RabbitMQ está rodando:");
    Console.WriteLine("   docker-compose up -d");
    Environment.Exit(1);
}

logger.LogInformation("👋 Email Service finalizado!");

static void SetupEmailInfrastructure(IModel channel, ILogger logger)
{
    channel.ExchangeDeclare("general_notifications", ExchangeType.Fanout, true);
    channel.ExchangeDeclare("ecommerce_events", ExchangeType.Topic, true);
    channel.ExchangeDeclare("payment_results", ExchangeType.Topic, true);
    
    var generalQueue = channel.QueueDeclare("email_general_queue", false, true, true, null);
    var orderQueue = channel.QueueDeclare("email_order_queue", false, true, true, null);
    var paymentQueue = channel.QueueDeclare("email_payment_queue", false, true, true, null);
    
    channel.QueueBind(generalQueue.QueueName, "general_notifications", "");
    channel.QueueBind(orderQueue.QueueName, "ecommerce_events", "ecommerce.order.*");
    channel.QueueBind(paymentQueue.QueueName, "payment_results", "payment.*");
    
    logger.LogInformation("📧 Infraestrutura de email configurada");
}

static async Task ProcessGeneralNotification(BasicDeliverEventArgs eventArgs, EmailConfig config, ILogger logger, int emailNumber)
{
    var body = eventArgs.Body.ToArray();
    var json = Encoding.UTF8.GetString(body);
    
    try
    {
        var notification = JsonSerializer.Deserialize<JsonElement>(json);
        var title = notification.GetProperty("Title").GetString();
        var message = notification.GetProperty("Message").GetString();

        var emailSubject = $"🔔 {title}";
        var emailBody = $"""
            <html>
            <body style="font-family: Arial, sans-serif; line-height: 1.6;">
                <h2 style="color: #2196F3;">📱 Notificação do Sistema</h2>
                <div style="background-color: #f5f5f5; padding: 15px; border-radius: 5px;">
                    <h3>{title}</h3>
                    <p>{message}</p>
                    <p style="color: #666; font-size: 12px;">
                        📅 Enviado em: {DateTime.Now:dd/MM/yyyy HH:mm:ss}<br>
                        🔖 Email #{emailNumber}
                    </p>
                </div>
            </body>
            </html>
            """;

        await SendEmail(config, emailSubject, emailBody, logger);
        
        logger.LogInformation("✅ [{EmailNumber:D3}] Email de notificação geral enviado", emailNumber);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "❌ Erro ao processar notificação geral");
    }
}

static async Task ProcessOrderEvent(BasicDeliverEventArgs eventArgs, EmailConfig config, ILogger logger, int emailNumber)
{
    var body = eventArgs.Body.ToArray();
    var json = Encoding.UTF8.GetString(body);
    var routingKey = eventArgs.RoutingKey;
    
    try
    {
        var orderEvent = JsonSerializer.Deserialize<JsonElement>(json);
        var orderId = orderEvent.GetProperty("OrderId").GetString();
        var customerId = orderEvent.GetProperty("CustomerId").GetString();
        var totalAmount = orderEvent.GetProperty("TotalAmount").GetDecimal();

        var emailSubject = $"🛒 Confirmação do Pedido {orderId}";
        var emailBody = $"""
            <html>
            <body style="font-family: Arial, sans-serif; line-height: 1.6;">
                <h2 style="color: #4CAF50;">✅ Pedido Confirmado!</h2>
                <div style="background-color: #f8f9fa; padding: 20px; border-radius: 8px; border-left: 4px solid #4CAF50;">
                    <h3>Detalhes do Pedido</h3>
                    <ul style="list-style: none; padding: 0;">
                        <li><strong>📋 Número do Pedido:</strong> {orderId}</li>
                        <li><strong>👤 Cliente:</strong> {customerId}</li>
                        <li><strong>💰 Valor Total:</strong> R$ {totalAmount:F2}</li>
                        <li><strong>📅 Data:</strong> {DateTime.Now:dd/MM/yyyy HH:mm:ss}</li>
                    </ul>
                    <p style="color: #666;">
                        Seu pedido foi recebido e está sendo processado. 
                        Você receberá updates sobre o status do pagamento e envio.
                    </p>
                    <p style="color: #666; font-size: 12px;">
                        📧 Email #{emailNumber} | 🔖 Evento: {routingKey}
                    </p>
                </div>
            </body>
            </html>
            """;

        await SendEmail(config, emailSubject, emailBody, logger);
        
        logger.LogInformation("✅ [{EmailNumber:D3}] Email de pedido enviado: {OrderId}", emailNumber, orderId);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "❌ Erro ao processar evento de pedido");
    }
}

static async Task ProcessPaymentEvent(BasicDeliverEventArgs eventArgs, EmailConfig config, ILogger logger, int emailNumber)
{
    var body = eventArgs.Body.ToArray();
    var json = Encoding.UTF8.GetString(body);
    var routingKey = eventArgs.RoutingKey;
    
    try
    {
        var paymentEvent = JsonSerializer.Deserialize<JsonElement>(json);
        var orderId = paymentEvent.GetProperty("OrderId").GetString();
        var amount = paymentEvent.GetProperty("Amount").GetDecimal();
        var result = paymentEvent.GetProperty("Result").GetString();
        var transactionId = paymentEvent.GetProperty("TransactionId").GetString();

        var isApproved = result == "approved";
        var status = isApproved ? "Aprovado" : "Rejeitado";
        var color = isApproved ? "#4CAF50" : "#f44336";
        var icon = isApproved ? "✅" : "❌";

        var emailSubject = $"💳 Pagamento {status} - Pedido {orderId}";
        var emailBody = $"""
            <html>
            <body style="font-family: Arial, sans-serif; line-height: 1.6;">
                <h2 style="color: {color};">{icon} Pagamento {status}</h2>
                <div style="background-color: #f8f9fa; padding: 20px; border-radius: 8px; border-left: 4px solid {color};">
                    <h3>Detalhes do Pagamento</h3>
                    <ul style="list-style: none; padding: 0;">
                        <li><strong>📋 Pedido:</strong> {orderId}</li>
                        <li><strong>💰 Valor:</strong> R$ {amount:F2}</li>
                        <li><strong>📊 Status:</strong> {status}</li>
                        <li><strong>🔖 Transação:</strong> {transactionId}</li>
                        <li><strong>📅 Data:</strong> {DateTime.Now:dd/MM/yyyy HH:mm:ss}</li>
                    </ul>
                    
                    {(isApproved ? 
                        "<p style='color: #4CAF50;'>🎉 <strong>Ótima notícia!</strong> Seu pagamento foi processado com sucesso. Seu pedido será enviado em breve.</p>" :
                        "<p style='color: #f44336;'>😔 <strong>Oops!</strong> Houve um problema com seu pagamento. Tente novamente ou entre em contato conosco.</p>"
                    )}
                    
                    <p style="color: #666; font-size: 12px;">
                        📧 Email #{emailNumber} | 🔖 Evento: {routingKey}
                    </p>
                </div>
            </body>
            </html>
            """;

        await SendEmail(config, emailSubject, emailBody, logger);
        
        logger.LogInformation("✅ [{EmailNumber:D3}] Email de pagamento enviado: {OrderId} - {Result}", 
            emailNumber, orderId, result);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "❌ Erro ao processar evento de pagamento");
    }
}

static async Task SendEmail(EmailConfig config, string subject, string htmlBody, ILogger logger)
{
    if (config.SimulationMode)
    {
        logger.LogInformation("📧 [SIMULAÇÃO] Enviando email: {Subject}", subject);
        await Task.Delay(200); // Simular tempo de envio
        return;
    }

    try
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(config.FromName, config.FromEmail));
        message.To.Add(new MailboxAddress("Cliente", config.FromEmail)); // Enviando para si mesmo como teste
        message.Subject = subject;

        var bodyBuilder = new BodyBuilder
        {
            HtmlBody = htmlBody
        };
        message.Body = bodyBuilder.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(config.SmtpServer, config.SmtpPort, MailKit.Security.SecureSocketOptions.StartTls);
        await client.AuthenticateAsync(config.Username, config.Password);
        await client.SendAsync(message);
        await client.DisconnectAsync(true);

        logger.LogInformation("📧 ✅ Email enviado com sucesso: {Subject}", subject);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "❌ Erro ao enviar email: {Subject}", subject);
    }
}

public class EmailConfig
{
    public string SmtpServer { get; set; } = "";
    public int SmtpPort { get; set; } = 587;
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string FromEmail { get; set; } = "";
    public string FromName { get; set; } = "";
    public bool SimulationMode { get; set; } = false;
}






