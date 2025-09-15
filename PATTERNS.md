# 🎯 RabbitMQ Patterns e Casos de Uso

Este documento explica quando e como usar cada padrão do RabbitMQ com exemplos práticos.

## 📊 Comparação dos Padrões

| Padrão      | Exchange Type    | Quando Usar             | Exemplos Reais                        |
| ----------- | ---------------- | ----------------------- | ------------------------------------- |
| Hello World | Default (Direct) | Comunicação simples 1:1 | Teste de conectividade                |
| Work Queues | Default (Direct) | Distribuição de carga   | Processamento de imagens, emails      |
| Pub/Sub     | Fanout           | Broadcasting            | Notificações push, cache invalidation |
| Routing     | Direct           | Filtering por tipo      | Logs por severidade, alertas          |
| Topics      | Topic            | Filtering hierárquico   | Eventos por região/serviço            |

## 🔄 Work Queues vs Pub/Sub

### Work Queues (Competing Consumers)

```
Producer → Queue → Worker1
                 → Worker2
                 → Worker3
```

- **Uso**: Uma mensagem é processada por apenas UM worker
- **Cenário**: Processamento de tarefas demoradas
- **Exemplo**: Redimensionar imagens, gerar relatórios

### Pub/Sub (Multiple Subscribers)

```
Publisher → Exchange → Queue1 → Service1
                    → Queue2 → Service2
                    → Queue3 → Service3
```

- **Uso**: Uma mensagem é recebida por TODOS os subscribers
- **Cenário**: Notificações, events, cache invalidation
- **Exemplo**: Notificar múltiplos serviços sobre nova compra

## 🎯 Direct vs Topic Exchange

### Direct Exchange

```
Routing Key: "error"
Message → Exchange → Queue (bound to "error")
```

- **Uso**: Matching exato da routing key
- **Exemplo**: Logs por severidade (info, warning, error)

### Topic Exchange

```
Routing Key: "br.payment.success"
Patterns: "br.*", "*.payment.*", "#.success"
Message → Exchange → Queues (matching patterns)
```

- **Uso**: Pattern matching com wildcards
- **Exemplo**: Eventos por região e tipo

## 🛒 Cenários de E-Commerce

### 1. Processamento de Pedidos

```
Order Created → Work Queue → Payment Workers
                          → Inventory Workers
                          → Shipping Workers
```

**Padrão**: Work Queues
**Por quê**: Cada pedido deve ser processado uma vez

### 2. Notificações de Status

```
Payment Success → Fanout → Email Service
                        → SMS Service
                        → Push Service
                        → Analytics
```

**Padrão**: Pub/Sub
**Por quê**: Todos os serviços precisam saber

### 3. Eventos por Região

```
Event: "us.payment.success"
Subscribers: "us.*", "*.payment.*", "#.success"
```

**Padrão**: Topics
**Por quê**: Filtering por múltiplos critérios

## ⚡ Patterns Avançados

### Dead Letter Queues

```csharp
var args = new Dictionary<string, object>
{
    {"x-dead-letter-exchange", "dlx"},
    {"x-dead-letter-routing-key", "failed"},
    {"x-message-ttl", 60000}
};
channel.QueueDeclare("main_queue", true, false, false, args);
```

### Priority Queues

```csharp
var args = new Dictionary<string, object>
{
    {"x-max-priority", 10}
};
channel.QueueDeclare("priority_queue", true, false, false, args);

var properties = channel.CreateBasicProperties();
properties.Priority = 5;
```

### TTL (Time To Live)

```csharp
var properties = channel.CreateBasicProperties();
properties.Expiration = "60000"; // 60 segundos
```

## 🔄 Retry Strategies

### Exponential Backoff

```csharp
public async Task<bool> ProcessWithRetry(Func<Task> operation, int maxRetries = 3)
{
    for (int i = 0; i < maxRetries; i++)
    {
        try
        {
            await operation();
            return true;
        }
        catch (Exception ex)
        {
            var delay = TimeSpan.FromSeconds(Math.Pow(2, i));
            await Task.Delay(delay);
        }
    }
    return false;
}
```

### Circuit Breaker Pattern

```csharp
public class CircuitBreaker
{
    private int _failureCount = 0;
    private DateTime _lastFailureTime = DateTime.MinValue;
    private readonly int _threshold = 5;
    private readonly TimeSpan _timeout = TimeSpan.FromMinutes(1);

    public async Task<T> Execute<T>(Func<Task<T>> operation)
    {
        if (_failureCount >= _threshold &&
            DateTime.Now - _lastFailureTime < _timeout)
        {
            throw new CircuitBreakerOpenException();
        }

        try
        {
            var result = await operation();
            _failureCount = 0;
            return result;
        }
        catch
        {
            _failureCount++;
            _lastFailureTime = DateTime.Now;
            throw;
        }
    }
}
```

## 📈 Performance Tips

### 1. Connection Management

```csharp
// ❌ Ruim: Nova conexão para cada operação
using var connection = factory.CreateConnection();

// ✅ Bom: Reutilizar conexão, múltiplos channels
private static IConnection _connection;
public IModel CreateChannel() => _connection.CreateModel();
```

### 2. Batch Processing

```csharp
// ✅ Processar mensagens em lotes
var messages = new List<string>();
for (int i = 0; i < batchSize; i++)
{
    messages.Add(GetNextMessage());
}
await ProcessBatch(messages);
```

### 3. Prefetch Count

```csharp
// Controlar quantas mensagens não confirmadas por worker
channel.BasicQos(prefetchSize: 0, prefetchCount: 10, global: false);
```

## 🔒 Security Best Practices

### 1. Virtual Hosts

```csharp
var factory = new ConnectionFactory()
{
    HostName = "localhost",
    VirtualHost = "/production", // Isolamento
    UserName = "app_user",
    Password = "secure_password"
};
```

### 2. SSL/TLS

```csharp
var factory = new ConnectionFactory()
{
    HostName = "rabbitmq.company.com",
    Port = 5671,
    Ssl = new SslOption
    {
        Enabled = true,
        ServerName = "rabbitmq.company.com",
        AcceptablePolicyErrors = SslPolicyErrors.RemoteCertificateNameMismatch
    }
};
```

## 🎯 Escolhendo o Padrão Certo

### Para Processamento de Tarefas

- **Work Queues**: Tarefas devem ser processadas uma vez
- **Priority Queues**: Tarefas têm diferentes prioridades
- **Delayed Queues**: Tarefas devem ser processadas no futuro

### Para Comunicação entre Serviços

- **Direct**: Comunicação direcionada (API calls síncronos)
- **Topic**: Events hierárquicos (microservices)
- **Fanout**: Broadcasting (cache invalidation)

### Para Logging e Monitoring

- **Direct**: Logs por severidade
- **Topic**: Logs por serviço/região
- **Fanout**: Logs para múltiplos destinos

## 🚨 Anti-Patterns a Evitar

### ❌ Não Faça

```csharp
// Não usar RabbitMQ como database
channel.BasicPublish("", "user_storage", null, userData);

// Não criar muitas conexões
for (int i = 0; i < 1000; i++)
{
    var conn = factory.CreateConnection(); // ❌
}

// Não ignorar acknowledgments
channel.BasicConsume("queue", autoAck: true, consumer); // ❌ perigoso
```

### ✅ Faça Assim

```csharp
// Use para messaging, não storage
var eventData = new { UserId = 123, Action = "Login" };

// Reutilize conexões
private static readonly IConnection Connection = factory.CreateConnection();

// Use acknowledgments manuais para garantias
channel.BasicConsume("queue", autoAck: false, consumer);
channel.BasicAck(deliveryTag, false);
```

## 📚 Recursos para Aprofundamento

- **Enterprise Integration Patterns**: Livro clássico sobre messaging
- **RabbitMQ in Action**: Livro específico sobre RabbitMQ
- **Microservices Patterns**: Padrões para arquiteturas distribuídas
- **Event-Driven Architecture**: Conceitos de sistemas orientados a eventos

---

**💡 Dica**: Comece simples e evolua conforme a necessidade. Nem todo sistema precisa de todos os padrões!


