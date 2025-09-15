# 🚀 RabbitMQ .NET Tutorial - Guia Completo de Mensageria

Este projeto demonstra todos os padrões fundamentais de mensageria usando RabbitMQ com .NET, desde conceitos básicos até arquiteturas de microserviços completas.

## 📋 Pré-requisitos

### Software Necessário

- **.NET 8.0 SDK** ou superior
- **Docker** e **Docker Compose**
- **Git** (para clonar o repositório)

### Verificação da Instalação

```bash
# Verificar .NET
dotnet --version
# Deve mostrar 8.x.x ou superior

# Verificar Docker
docker --version
docker-compose --version
```

## 🛠️ Configuração do Ambiente

### 1. Clonar o Repositório

```bash
git clone <seu-repositorio>
cd rabbitmq-project
```

### 2. Iniciar RabbitMQ

```bash
# Iniciar RabbitMQ em background
docker-compose up -d

# Verificar se está rodando
docker-compose ps
```

### 3. Compilar o Projeto

```bash
# Restaurar dependências e compilar
dotnet build

# Verificar se não há erros
echo $?  # Deve retornar 0
```

### 4. Acessar Interface de Gerenciamento

- **URL**: http://localhost:15672
- **Usuário**: admin
- **Senha**: admin123

## 📚 Tutoriais e Padrões de Mensageria

### 1. 🎯 Hello World (Producer/Consumer)

**Conceito**: Comunicação simples um-para-um

```bash
# Terminal 1 - Iniciar Consumer
dotnet run --project 01.HelloWorld/Consumer

# Terminal 2 - Executar Producer
dotnet run --project 01.HelloWorld/Producer
```

**O que acontece**:

- Producer envia uma mensagem para a fila "hello"
- Consumer recebe e processa a mensagem
- Conexão simples e direta

**Casos de uso**:

- Notificações simples
- Processamento de comandos
- Comunicação entre componentes

---

### 2. ⚙️ Work Queues (Producer/Workers)

**Conceito**: Distribuição de carga entre múltiplos trabalhadores

```bash
# Terminal 1 - Worker 1
dotnet run --project 02.WorkQueues/Worker

# Terminal 2 - Worker 2
dotnet run --project 02.WorkQueues/Worker

# Terminal 3 - Worker 3
dotnet run --project 02.WorkQueues/Worker

# Terminal 4 - Enviar tarefas
dotnet run --project 02.WorkQueues/Producer
```

**O que acontece**:

- Producer envia 10 tarefas diferentes
- Workers competem pelas tarefas (round-robin)
- Acknowledgment manual garante que tarefas não se percam
- QoS evita sobrecarga de workers

**Casos de uso**:

- Processamento de imagens
- Geração de relatórios
- Envio de emails em massa
- Processamento de pagamentos

---

### 3. 📡 Publish/Subscribe (Publisher/Subscribers)

**Conceito**: Broadcasting para múltiplos consumidores

```bash
# Terminal 1 - Email Service
dotnet run --project 03.PublishSubscribe/Subscriber EmailService

# Terminal 2 - SMS Service
dotnet run --project 03.PublishSubscribe/Subscriber SMSService

# Terminal 3 - Push Service
dotnet run --project 03.PublishSubscribe/Subscriber PushService

# Terminal 4 - Publicar notificações
dotnet run --project 03.PublishSubscribe/Publisher
```

**O que acontece**:

- Publisher envia notificações para exchange fanout
- Todos os subscribers recebem todas as mensagens
- Cada subscriber processa de forma independente
- Filas temporárias criadas automaticamente

**Casos de uso**:

- Sistema de notificações
- Atualizações de status
- Broadcasting de eventos
- Alertas do sistema

---

### 4. 🎯 Routing (Sender/Receivers)

**Conceito**: Roteamento baseado em critérios

```bash
# Terminal 1 - Error Logger
ROUTING_KEY=error dotnet run --project 04.Routing/Receiver

# Terminal 2 - Warning Logger
ROUTING_KEY=warning dotnet run --project 04.Routing/Receiver

# Terminal 3 - Info Logger
ROUTING_KEY=info dotnet run --project 04.Routing/Receiver

# Terminal 4 - Enviar logs
dotnet run --project 04.Routing/Sender
```

**O que acontece**:

- Sender envia logs com diferentes níveis (info, warning, error)
- Receivers filtram mensagens por routing key
- Apenas mensagens relevantes são processadas
- Exchange direct faz o roteamento

**Casos de uso**:

- Sistema de logs
- Processamento baseado em prioridade
- Roteamento de pedidos
- Distribuição por região

---

### 5. 🌐 Topics (Publisher/Subscribers)

**Conceito**: Roteamento avançado com wildcards

```bash
# Terminal 1 - Todos os logs de User
TOPIC_PATTERN="user.*" dotnet run --project 05.Topics/Subscriber

# Terminal 2 - Logs críticos de qualquer módulo
TOPIC_PATTERN="*.critical" dotnet run --project 05.Topics/Subscriber

# Terminal 3 - Todos os logs
TOPIC_PATTERN="#" dotnet run --project 05.Topics/Subscriber

# Terminal 4 - Publicar eventos
dotnet run --project 05.Topics/Publisher
```

**O que acontece**:

- Publisher envia eventos com routing keys hierárquicas
- Subscribers se inscrevem usando patterns (\* = uma palavra, # = qualquer coisa)
- Roteamento flexível baseado em patterns
- Exchange topic faz o matching

**Casos de uso**:

- Sistema de logs hierárquico
- Eventos de microserviços
- Monitoramento por módulos
- Alertas condicionais

---

### 6. 🛒 E-Commerce (Microserviços Completos)

**Conceito**: Arquitetura completa de microserviços

```bash
# Terminal 1 - Notification Service
dotnet run --project 06.ECommerce/NotificationService

# Terminal 2 - Payment Service
dotnet run --project 06.ECommerce/PaymentService

# Terminal 3 - Criar pedidos
dotnet run --project 06.ECommerce/OrderService
```

**O que acontece**:

- OrderService cria pedidos e publica eventos
- PaymentService processa pagamentos com prioridade
- NotificationService envia notificações multi-canal
- Múltiplos exchanges trabalhando juntos

**Arquitetura**:

- **Work Queue**: Processamento de pagamentos
- **Topic Exchange**: Eventos de negócio
- **Fanout Exchange**: Notificações gerais

**Casos de uso**:

- E-commerce completo
- Sistema de pedidos
- Processamento de pagamentos
- Notificações automáticas

---

### 7. 📧 Email Service (Exemplo Avançado)

**Conceito**: Sistema completo de emails

```bash
# Terminal 1 - Email Service (Consumer)
dotnet run --project 07.EmailService

# Terminal 2 - Email Publisher (Producer)
dotnet run --project 08.EmailPublisher
```

**O que acontece**:

- EmailPublisher envia diferentes tipos de eventos
- EmailService converte eventos em emails formatados
- Diferentes templates baseados no tipo de evento
- Sistema de retry e error handling

**Tipos de email**:

- Notificações gerais
- Confirmação de pedidos
- Pagamentos aprovados/rejeitados
- Recuperação de carrinho

## 🧪 Testando os Exemplos

### Teste Rápido de Todos os Padrões

```bash
# Script automatizado para testar tudo
./run-examples.sh
```

### Monitoramento em Tempo Real

1. **Interface Web do RabbitMQ**:

   - Acesse: http://localhost:15672
   - Monitore filas, exchanges e conexões

2. **Logs dos Aplicações**:

   - Cada terminal mostra logs estruturados
   - Observe o fluxo de mensagens

3. **Métricas Importantes**:
   - Mensagens por segundo
   - Tamanho das filas
   - Conexões ativas
   - Memory/CPU usage

### Cenários de Teste Específicos

#### Teste de Carga (Work Queues)

```bash
# Iniciar 5 workers
for i in {1..5}; do
  WORKER_ID="Worker-$i" dotnet run --project 02.WorkQueues/Worker &
done

# Enviar tarefas
dotnet run --project 02.WorkQueues/Producer
```

#### Teste de Broadcasting (Pub/Sub)

```bash
# Iniciar múltiplos subscribers
dotnet run --project 03.PublishSubscribe/Subscriber EmailService &
dotnet run --project 03.PublishSubscribe/Subscriber SMSService &
dotnet run --project 03.PublishSubscribe/Subscriber PushService &

# Publicar notificações
dotnet run --project 03.PublishSubscribe/Publisher
```

#### Teste de Filtros (Topics)

```bash
# Subscribers com filtros diferentes
TOPIC_PATTERN="order.*" dotnet run --project 05.Topics/Subscriber &
TOPIC_PATTERN="payment.*" dotnet run --project 05.Topics/Subscriber &
TOPIC_PATTERN="#" dotnet run --project 05.Topics/Subscriber &

# Publicar eventos variados
dotnet run --project 05.Topics/Publisher
```

## 🔧 Troubleshooting

### Problemas Comuns

#### RabbitMQ não está rodando

```bash
# Verificar status
docker-compose ps

# Reiniciar se necessário
docker-compose down
docker-compose up -d

# Ver logs se houver problemas
docker-compose logs rabbitmq
```

#### Erro de compilação .NET

```bash
# Limpar e rebuildar
dotnet clean
dotnet restore
dotnet build

# Verificar versão do .NET
dotnet --version
```

#### Porta já em uso

```bash
# Verificar o que está usando a porta 5672
lsof -i :5672

# Verificar o que está usando a porta 15672
lsof -i :15672

# Parar docker-compose se necessário
docker-compose down
```

#### Problemas de conexão

```bash
# Verificar se RabbitMQ está respondendo
curl http://localhost:15672

# Verificar conectividade
telnet localhost 5672
```

### Logs e Debugging

#### Aumentar nível de log

```bash
# Exportar variável de ambiente para debug
export DOTNET_LOGGING__LOGLEVEL__DEFAULT=Debug

# Rodar aplicação
dotnet run --project <projeto>
```

#### Monitorar filas vazias

```bash
# Verificar no Management UI
# Ou via CLI:
docker exec rabbitmq rabbitmqctl list_queues
```

## 📊 Conceitos Aprendidos

### Padrões de Messaging

- ✅ **Point-to-Point**: Comunicação direta (Hello World)
- ✅ **Work Distribution**: Distribuição de carga (Work Queues)
- ✅ **Publish/Subscribe**: Broadcasting (Pub/Sub)
- ✅ **Routing**: Filtragem de mensagens (Routing)
- ✅ **Topics**: Roteamento avançado (Topics)
- ✅ **Event-Driven Architecture**: Microserviços (E-Commerce)

### Recursos RabbitMQ

- ✅ **Conexões e Channels**: Gerenciamento de recursos
- ✅ **Exchanges**: Direct, Fanout, Topic, Headers
- ✅ **Queues**: Declaração e configuração
- ✅ **Bindings**: Vinculação de filas a exchanges
- ✅ **Routing Keys**: Roteamento de mensagens
- ✅ **Message Acknowledgment**: Garantia de entrega
- ✅ **Message Persistence**: Durabilidade
- ✅ **QoS**: Controle de fluxo
- ✅ **Error Handling**: Tratamento de erros

### Patterns de Produção

- ✅ **Connection Pooling**: Shared/ConnectionHelper.cs
- ✅ **Graceful Shutdown**: Cancelation tokens
- ✅ **Structured Logging**: Microsoft.Extensions.Logging
- ✅ **Retry Logic**: Error handling com requeue
- ✅ **Health Checks**: Connection monitoring
- ✅ **Configuration Management**: Environment variables

## 🚀 Próximos Passos

### Para Produção

1. **Security**: Implementar autenticação e autorização
2. **Monitoring**: Adicionar métricas com Prometheus
3. **Scaling**: Configurar clusters RabbitMQ
4. **Performance**: Otimizar throughput e latência
5. **Backup**: Implementar backup de filas críticas

### Exercícios Avançados

1. Implementar Dead Letter Queues
2. Criar sistema de retry com backoff exponencial
3. Adicionar tracing distribuído
4. Implementar rate limiting
5. Criar dashboard de monitoramento

## 📖 Documentação Adicional

- [PATTERNS.md](PATTERNS.md) - Detalhes dos padrões de messaging
- [EXAMPLES.md](EXAMPLES.md) - Casos de uso reais e cenários
- [STATUS.md](STATUS.md) - Status atual do projeto

## 🤝 Contribuição

Este projeto é para fins educacionais. Sinta-se livre para:

- Criar issues com dúvidas
- Sugerir melhorias
- Adicionar novos exemplos
- Melhorar a documentação

---

**💡 Status**: ✅ **PROJETO COMPLETO E PRONTO PARA USO**

_Todos os exemplos testados e funcionando com .NET 8+ e RabbitMQ 3.12+_
