# 📧 Tutorial: Enviando Emails Reais com RabbitMQ

Este tutorial mostra como integrar o RabbitMQ com envio real de emails usando SMTP.

## 🎯 **O que Você Vai Aprender**

- ✅ Integrar RabbitMQ com MailKit (SMTP)
- ✅ Processar mensagens e enviar emails HTML
- ✅ Configurar Gmail, Outlook e outros provedores
- ✅ Diferentes tipos de notificações por email
- ✅ Padrões de email transacional

## 📋 **Pré-requisitos**

1. **RabbitMQ rodando**: `docker-compose up -d`
2. **Projeto compilado**: `dotnet build`
3. **Conta de email** (Gmail, Outlook, etc.)

## 🔧 **Configuração do Email**

### Opção 1: Script Automático

```bash
cd 07.EmailService
./email-setup.sh
```

### Opção 2: Manual

#### Para Gmail:

1. Acesse: https://myaccount.google.com/security
2. Habilite "Verificação em 2 etapas"
3. Crie uma "Senha de app"
4. Configure as variáveis:

```bash
export EMAIL_USERNAME="seu.email@gmail.com"
export EMAIL_PASSWORD="sua_senha_de_app"  # NÃO use sua senha normal!
export FROM_EMAIL="seu.email@gmail.com"
export FROM_NAME="Seu Nome"
```

#### Para Outlook/Hotmail:

```bash
export EMAIL_USERNAME="seu.email@outlook.com"
export EMAIL_PASSWORD="sua_senha_de_app"
export FROM_EMAIL="seu.email@outlook.com"
export FROM_NAME="Seu Nome"
export SMTP_SERVER="smtp-mail.outlook.com"
export SMTP_PORT="587"
```

## 🚀 **Como Usar**

### 1. **Iniciar o Email Service**

```bash
# Terminal 1 - Consumidor de emails
dotnet run --project 07.EmailService
```

### 2. **Enviar Mensagens que Viram Emails**

```bash
# Terminal 2 - Publicador
dotnet run --project 08.EmailPublisher
```

### 3. **Ou usar outros serviços existentes**

```bash
# Os serviços do e-commerce também enviam emails automaticamente
dotnet run --project 06.ECommerce/OrderService
```

## 📧 **Tipos de Email Suportados**

### 1. **Notificações Gerais** (Fanout Exchange)

- **Fonte**: `general_notifications` exchange
- **Exemplo**: Promoções, avisos do sistema
- **Template**: HTML colorido com branding

### 2. **Confirmações de Pedido** (Topic Exchange)

- **Fonte**: `ecommerce_events` exchange
- **Routing**: `ecommerce.order.*`
- **Exemplo**: "Pedido #123 confirmado"
- **Template**: Detalhes do pedido formatados

### 3. **Status de Pagamento** (Topic Exchange)

- **Fonte**: `payment_results` exchange
- **Routing**: `payment.approved` ou `payment.rejected`
- **Exemplo**: "Pagamento aprovado" ou "Problema no pagamento"
- **Template**: Cores diferentes para sucesso/erro

## 🎨 **Templates de Email**

### Notificação Geral

```html
<h2 style="color: #2196F3;">📱 Notificação do Sistema</h2>
<div style="background-color: #f5f5f5; padding: 15px;">
  <h3>🎉 Promoção Especial!</h3>
  <p>Aproveite 50% OFF em todos os produtos!</p>
</div>
```

### Confirmação de Pedido

```html
<h2 style="color: #4CAF50;">✅ Pedido Confirmado!</h2>
<ul>
  <li><strong>📋 Número:</strong> ORD20241215001</li>
  <li><strong>💰 Valor:</strong> R$ 299,90</li>
  <li><strong>👤 Cliente:</strong> CUST123</li>
</ul>
```

### Pagamento Aprovado

```html
<h2 style="color: #4CAF50;">✅ Pagamento Aprovado</h2>
<p style="color: #4CAF50;">
  🎉 Ótima notícia! Seu pagamento foi processado com sucesso.
</p>
```

## 🔄 **Fluxo Completo**

```
1. Aplicação → RabbitMQ Exchange
                     ↓
2. EmailService ← RabbitMQ Queue
                     ↓
3. MailKit → SMTP Server (Gmail/Outlook)
                     ↓
4. 📧 Email → Cliente
```

## 🎛️ **Menu do EmailPublisher**

```
📧 Escolha o tipo de email para enviar:
1. Notificação Geral
2. Confirmação de Pedido
3. Pagamento Aprovado
4. Pagamento Rejeitado
5. Enviar Todos os Tipos (Demo)
0. Sair
```

## 🧪 **Modo Simulação**

Se você não configurar as variáveis de email, o sistema roda em **modo simulação**:

- ✅ Processa todas as mensagens normalmente
- ✅ Mostra logs de envio
- ❌ NÃO envia emails reais
- 💡 Perfeito para testes e desenvolvimento

## 📊 **Monitoramento**

### Logs do EmailService

```
📧 [SIMULAÇÃO] Enviando email: 🎉 Promoção Especial!
📧 ✅ Email enviado com sucesso: ✅ Pedido Confirmado!
📊 Total de emails enviados: 15
```

### RabbitMQ Management UI

- **URL**: http://localhost:15672
- **User**: admin / admin123
- **Verifique**: Filas `email_*_queue` e exchanges

## 🔐 **Segurança**

### ⚠️ **IMPORTANTE**

- ❌ **NUNCA** use sua senha normal do email
- ✅ **USE** senhas de app (2FA habilitado)
- ❌ **NUNCA** commite o arquivo `.env`
- ✅ **USE** variáveis de ambiente em produção

### Senhas de App

- **Gmail**: https://support.google.com/accounts/answer/185833
- **Outlook**: https://account.live.com/proofs/manage
- **Yahoo**: https://help.yahoo.com/kb/generate-manage-third-party-passwords-sln15241.html

## 🛠️ **Troubleshooting**

### "Senha incorreta"

- ✅ Use senha de app, não senha normal
- ✅ Verifique se 2FA está habilitado
- ✅ Recrie a senha de app

### "Conexão recusada"

- ✅ Verifique SMTP_SERVER e SMTP_PORT
- ✅ Teste conectividade de rede
- ✅ Alguns provedores bloqueiam SMTP

### "Certificado SSL"

- ✅ Use porta 587 (StartTLS)
- ✅ Evite porta 465 (SSL direto)
- ✅ Verifique configurações do provedor

### Emails não chegam

- ✅ Verifique pasta de spam
- ✅ Aguarde alguns minutos
- ✅ Verifique limites de envio do provedor

## 🎯 **Casos de Uso Reais**

### E-Commerce

- ✅ Confirmação de pedido
- ✅ Status de pagamento
- ✅ Código de rastreamento
- ✅ Produtos recomendados

### SaaS/Sistema

- ✅ Boas-vindas a novos usuários
- ✅ Alertas de segurança
- ✅ Relatórios periódicos
- ✅ Manutenções programadas

### IoT/Monitoramento

- ✅ Alertas críticos
- ✅ Relatórios de status
- ✅ Falhas de equipamento
- ✅ Métricas diárias

## 📈 **Próximos Passos**

### Melhorias Possíveis

1. **Templates Avançados**: Usar Razor ou Handlebars
2. **Anexos**: PDFs, relatórios, faturas
3. **Múltiplos Destinatários**: Lists de mailing
4. **Scheduling**: Envio programado
5. **Analytics**: Tracking de abertura/clique
6. **A/B Testing**: Diferentes templates

### Integração com Outros Serviços

- **SendGrid**: Para volumes altos
- **Amazon SES**: Custo reduzido
- **Mailgun**: APIs avançadas
- **PostMark**: Deliverability alta

---

## 💡 **Dica Final**

Este exemplo demonstra como RabbitMQ pode ser usado para **desacoplar** a geração de eventos da entrega de emails. Isso permite:

- ✅ **Escalabilidade**: Múltiplos workers processando emails
- ✅ **Resiliência**: Retry automático em falhas
- ✅ **Flexibilidade**: Diferentes tipos de email sem modificar produtores
- ✅ **Monitoramento**: Visibilidade completa do pipeline

**Experimente** enviar diferentes tipos de mensagem e veja como elas se transformam em emails bem formatados! 🎉






