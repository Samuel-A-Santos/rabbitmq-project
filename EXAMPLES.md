# 💡 Exemplos Práticos de Uso do RabbitMQ

Este documento apresenta cenários reais onde cada padrão do RabbitMQ é aplicado.

## 🏪 E-Commerce Completo

### 📦 Fluxo de Pedido

```
Cliente faz pedido → Order Service
                   ↓
                   Work Queue (Payment Processing)
                   ↓
                   Payment Service → Success/Failure
                   ↓
                   Topic Exchange (Order Events)
                   ↓
                   ├── Inventory Service (stock update)
                   ├── Shipping Service (prepare shipment)
                   ├── Email Service (confirmation)
                   └── Analytics Service (metrics)
```

### 🛍️ Implementação Detalhada

#### 1. Order Service (Producer)

```csharp
public async Task ProcessOrder(Order order)
{
    // 1. Send to payment queue (Work Queue)
    await SendToPaymentQueue(order);

    // 2. Publish order created event (Topic)
    await PublishEvent("order.created", order);

    // 3. Send general notification (Fanout)
    await NotifyAllServices($"New order: {order.Id}");
}
```

#### 2. Payment Service (Worker)

```csharp
public async Task ProcessPayment(Order order)
{
    try
    {
        var result = await PaymentGateway.Process(order);

        if (result.Success)
        {
            await PublishEvent("payment.success", result);
        }
        else
        {
            await PublishEvent("payment.failed", result);
        }
    }
    catch (Exception ex)
    {
        // Retry logic or send to DLQ
        await HandlePaymentError(order, ex);
    }
}
```

## 🏭 Sistema de Manufatura

### 📊 Monitoramento de Produção

```
Sensores IoT → Topic Exchange
             ↓
             Pattern: "factory.{line}.{sensor}.{metric}"
             ↓
             ├── "factory.line1.temperature.*" → Cooling System
             ├── "factory.*.pressure.high" → Safety Service
             ├── "factory.line2.*" → Line 2 Monitor
             └── "factory.#" → General Dashboard
```

### 🔧 Implementação

```csharp
// Sensor data publisher
public async Task PublishSensorData(string factory, string line, string sensor, double value)
{
    var routingKey = $"factory.{line}.{sensor}.{GetMetricType(value)}";
    var data = new SensorReading
    {
        Factory = factory,
        Line = line,
        Sensor = sensor,
        Value = value,
        Timestamp = DateTime.UtcNow,
        Critical = IsCritical(value)
    };

    await PublishToTopic("sensor_data", routingKey, data);
}

// Safety monitoring service
public void SetupSafetyMonitoring()
{
    // Subscribe to all critical alerts
    Subscribe("sensor_data", "factory.*.*.critical");
    Subscribe("sensor_data", "factory.*.pressure.high");
    Subscribe("sensor_data", "factory.*.temperature.high");
}
```

## 🏥 Sistema Hospitalar

### 🚨 Alertas Médicos

```
Patient Monitor → Direct Exchange
                ↓
                Routing by severity
                ↓
                ├── "critical" → ICU Staff + Doctor on Call
                ├── "high" → Nurse Station
                ├── "medium" → Monitoring System
                └── "low" → Log Only
```

### 💊 Medicação

```
Prescription → Work Queue → Pharmacy Workers
                         ↓
                         Preparation Complete
                         ↓
                         Fanout → Nurse Station
                               → Patient App
                               → Insurance
                               → Medical Record
```

### 🏥 Implementação

```csharp
public class PatientMonitoringService
{
    public async Task ProcessVitalSigns(PatientVitals vitals)
    {
        var severity = CalculateSeverity(vitals);
        var routingKey = severity.ToString().ToLower();

        var alert = new MedicalAlert
        {
            PatientId = vitals.PatientId,
            Severity = severity,
            VitalSigns = vitals,
            Timestamp = DateTime.UtcNow,
            RoomNumber = vitals.RoomNumber
        };

        // Send to appropriate medical staff
        await PublishToDirect("medical_alerts", routingKey, alert);

        // Also log everything for medical records
        await PublishToFanout("medical_logs", alert);
    }
}
```

## 📱 Sistema de Notificações

### 🔔 Multi-channel Notifications

```
Event → Topic Exchange
      ↓
      Pattern: "{region}.{service}.{priority}"
      ↓
      ├── "us.order.high" → SMS + Email + Push
      ├── "br.payment.*" → Email + WhatsApp
      ├── "*.system.critical" → Slack + PagerDuty
      └── "eu.#" → GDPR Compliant Services Only
```

### 📧 Implementação

```csharp
public class NotificationService
{
    public async Task SetupSubscriptions()
    {
        // Email service - all notifications
        Subscribe("notifications", "#");

        // SMS service - only high priority
        Subscribe("notifications", "*.*.high");
        Subscribe("notifications", "*.*.critical");

        // Push service - mobile events
        Subscribe("notifications", "*.order.*");
        Subscribe("notifications", "*.payment.*");

        // Slack - system events
        Subscribe("notifications", "*.system.*");
    }

    public async Task ProcessNotification(string routingKey, Notification notification)
    {
        var parts = routingKey.Split('.');
        var region = parts[0];
        var service = parts[1];
        var priority = parts[2];

        var channels = DetermineChannels(region, service, priority);

        await Task.WhenAll(channels.Select(channel =>
            SendNotification(channel, notification)));
    }
}
```

## 🎮 Sistema de Gaming

### 🏆 Matchmaking

```
Player Request → Work Queue → Matchmaking Workers
                           ↓
                           Match Found
                           ↓
                           Fanout → Game Server
                                  → Player 1 Client
                                  → Player 2 Client
                                  → Stats Service
                                  → Leaderboard
```

### 📊 Game Events

```
Game Event → Topic Exchange
           ↓
           Pattern: "{game}.{event_type}.{player_level}"
           ↓
           ├── "fps.kill.pro" → Pro League Stats
           ├── "mmo.levelup.*" → Achievement System
           ├── "*.purchase.*" → Revenue Analytics
           └── "puzzle.#" → Puzzle Game Analytics
```

### 🎮 Implementação

```csharp
public class GameEventService
{
    public async Task PublishGameEvent(GameEvent gameEvent)
    {
        var routingKey = $"{gameEvent.GameType}.{gameEvent.EventType}.{gameEvent.PlayerLevel}";

        await PublishToTopic("game_events", routingKey, gameEvent);

        // Also send to real-time dashboard
        if (gameEvent.IsRealtimeEvent)
        {
            await PublishToFanout("realtime_events", gameEvent);
        }
    }
}

public class MatchmakingService
{
    public async Task ProcessMatchRequest(MatchRequest request)
    {
        // Add to appropriate queue based on skill level
        var queueName = $"matchmaking_{request.SkillLevel}";
        await SendToWorkQueue(queueName, request);
    }

    public async Task CreateMatch(List<Player> players)
    {
        var match = new Match
        {
            Players = players,
            GameMode = DetermineGameMode(players),
            ServerId = AssignServer()
        };

        // Notify all systems about the new match
        await PublishToFanout("match_created", match);
    }
}
```

## 🚚 Sistema de Logística

### 📦 Rastreamento de Entrega

```
Package Update → Topic Exchange
               ↓
               Pattern: "{region}.{carrier}.{status}"
               ↓
               ├── "br.correios.delivered" → BR Customer Service
               ├── "us.fedex.*" → US Operations
               ├── "*.*.delivered" → Customer Notifications
               └── "*.*.delayed" → Exception Handling
```

### 🚛 Route Optimization

```
Delivery Request → Work Queue → Route Optimization Workers
                             ↓
                             Optimized Route
                             ↓
                             Direct Exchange (by priority)
                             ↓
                             ├── "express" → Express Delivery Service
                             ├── "standard" → Standard Delivery Service
                             └── "economy" → Economy Delivery Service
```

### 🚚 Implementação

```csharp
public class LogisticsService
{
    public async Task UpdatePackageStatus(Package package, string status)
    {
        var routingKey = $"{package.Region}.{package.Carrier}.{status}";

        var update = new PackageUpdate
        {
            PackageId = package.Id,
            TrackingNumber = package.TrackingNumber,
            Status = status,
            Location = package.CurrentLocation,
            Timestamp = DateTime.UtcNow,
            EstimatedDelivery = CalculateETA(package)
        };

        await PublishToTopic("package_tracking", routingKey, update);
    }

    public async Task ProcessDeliveryRequest(DeliveryRequest request)
    {
        // Optimize route
        var optimizedRoute = await RouteOptimizer.Optimize(request);

        // Send to appropriate delivery service based on priority
        var routingKey = request.Priority.ToString().ToLower();
        await PublishToDirect("delivery_assignments", routingKey, optimizedRoute);
    }
}
```

## 🏦 Sistema Bancário

### 💳 Processamento de Transações

```
Transaction → Work Queue → Fraud Detection Workers
                        ↓
                        Approved/Rejected
                        ↓
                        Topic Exchange
                        ↓
                        Pattern: "{account_type}.{transaction_type}.{result}"
                        ↓
                        ├── "premium.transfer.approved" → Instant Processing
                        ├── "*.withdrawal.rejected" → Security Team
                        ├── "business.*.approved" → Business Analytics
                        └── "*.*.rejected" → Fraud Investigation
```

### 📊 Risk Assessment

```
Account Activity → Fanout → Credit Score Service
                         → Fraud Detection
                         → Compliance Monitor
                         → Customer Analytics
                         → Risk Assessment
```

### 🏦 Implementação

```csharp
public class BankingService
{
    public async Task ProcessTransaction(Transaction transaction)
    {
        // Send to fraud detection queue
        await SendToWorkQueue("fraud_detection", transaction);

        // Real-time monitoring
        await PublishToFanout("transaction_monitoring", transaction);
    }

    public async Task PublishTransactionResult(Transaction transaction, string result)
    {
        var routingKey = $"{transaction.AccountType}.{transaction.Type}.{result}";

        var event = new TransactionEvent
        {
            TransactionId = transaction.Id,
            AccountId = transaction.AccountId,
            Amount = transaction.Amount,
            Result = result,
            RiskScore = transaction.RiskScore,
            Timestamp = DateTime.UtcNow
        };

        await PublishToTopic("transaction_results", routingKey, event);
    }
}
```

## 🎯 Métricas e KPIs por Setor

### E-Commerce

- **Work Queues**: 95% das transações processadas em < 5s
- **Topics**: 99.9% de delivery rate para eventos críticos
- **Fanout**: Notificações entregues em < 1s

### Manufatura

- **Topics**: 100,000+ mensagens/segundo de sensores IoT
- **Direct**: Alertas críticos processados em < 100ms
- **Work Queues**: 99.99% uptime para sistemas de segurança

### Gaming

- **Fanout**: Eventos em tempo real < 50ms latência
- **Work Queues**: Matchmaking médio < 30s
- **Topics**: 1M+ eventos de jogo por hora

---

**💡 Lições Aprendidas**: Cada padrão tem seu lugar. A chave é entender o problema antes de escolher a solução!


