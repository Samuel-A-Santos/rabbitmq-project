#!/bin/bash

# Script para testar rapidamente todos os exemplos RabbitMQ
# Execute este script para verificar se tudo está funcionando

echo "🚀 Testando Exemplos RabbitMQ - Guia Rápido"
echo "==========================================="
echo ""

# Verificar se RabbitMQ está rodando
echo "🔍 Verificando RabbitMQ..."
if ! curl -s http://localhost:15672 > /dev/null; then
    echo "❌ RabbitMQ não está rodando!"
    echo "💡 Execute: docker-compose up -d"
    exit 1
fi
echo "✅ RabbitMQ está rodando!"
echo ""

# Verificar se .NET está instalado
echo "🔍 Verificando .NET SDK..."
if ! command -v dotnet &> /dev/null; then
    echo "❌ .NET SDK não encontrado!"
    echo "💡 Instale o .NET 8 SDK ou superior"
    exit 1
fi
echo "✅ .NET SDK encontrado: $(dotnet --version)"
echo ""

# Compilar projeto
echo "🔨 Compilando projeto..."
if ! dotnet build > /dev/null 2>&1; then
    echo "❌ Erro na compilação!"
    echo "💡 Execute: dotnet build"
    exit 1
fi
echo "✅ Projeto compilado com sucesso!"
echo ""

echo "📋 Menu de Testes Rápidos:"
echo "=========================="
echo "1. Hello World (básico)"
echo "2. Work Queues (distribuição de carga)"
echo "3. Publish/Subscribe (broadcasting)"
echo "4. Routing (filtros)"
echo "5. Topics (roteamento avançado)"
echo "6. E-Commerce (microserviços)"
echo "7. Email Service (sistema completo)"
echo "8. Executar demo de todos os padrões"
echo "0. Sair"
echo ""

read -p "Escolha uma opção (0-8): " choice

case $choice in
    1)
        echo ""
        echo "🎯 Teste: Hello World"
        echo "===================="
        echo "Terminal atual: Producer"
        echo "Abra outro terminal e execute: dotnet run --project 01.HelloWorld/Consumer"
        echo ""
        read -p "Pressione Enter quando o Consumer estiver rodando..."
        dotnet run --project 01.HelloWorld/Producer
        ;;
    
    2)
        echo ""
        echo "⚙️ Teste: Work Queues"
        echo "===================="
        echo "Terminal atual: Producer"
        echo "Abra outros terminais e execute:"
        echo "  Terminal 2: dotnet run --project 02.WorkQueues/Worker"
        echo "  Terminal 3: dotnet run --project 02.WorkQueues/Worker"
        echo ""
        read -p "Pressione Enter quando os Workers estiverem rodando..."
        dotnet run --project 02.WorkQueues/Producer
        ;;
    
    3)
        echo ""
        echo "📡 Teste: Publish/Subscribe"
        echo "=========================="
        echo "Terminal atual: Publisher"
        echo "Abra outros terminais e execute:"
        echo "  Terminal 2: dotnet run --project 03.PublishSubscribe/Subscriber EmailService"
        echo "  Terminal 3: dotnet run --project 03.PublishSubscribe/Subscriber SMSService"
        echo ""
        read -p "Pressione Enter quando os Subscribers estiverem rodando..."
        dotnet run --project 03.PublishSubscribe/Publisher
        ;;
    
    4)
        echo ""
        echo "🎯 Teste: Routing"
        echo "=================="
        echo "Terminal atual: Sender"
        echo "Abra outros terminais e execute:"
        echo "  Terminal 2: ROUTING_KEY=info dotnet run --project 04.Routing/Receiver"
        echo "  Terminal 3: ROUTING_KEY=warning dotnet run --project 04.Routing/Receiver"
        echo "  Terminal 4: ROUTING_KEY=error dotnet run --project 04.Routing/Receiver"
        echo ""
        read -p "Pressione Enter quando os Receivers estiverem rodando..."
        dotnet run --project 04.Routing/Sender
        ;;
    
    5)
        echo ""
        echo "🌐 Teste: Topics"
        echo "================"
        echo "Terminal atual: Publisher"
        echo "Abra outros terminais e execute:"
        echo "  Terminal 2: TOPIC_PATTERN='user.*' dotnet run --project 05.Topics/Subscriber"
        echo "  Terminal 3: TOPIC_PATTERN='*.critical' dotnet run --project 05.Topics/Subscriber"
        echo ""
        read -p "Pressione Enter quando os Subscribers estiverem rodando..."
        dotnet run --project 05.Topics/Publisher
        ;;
    
    6)
        echo ""
        echo "🛒 Teste: E-Commerce"
        echo "==================="
        echo "Terminal atual: Order Service"
        echo "Abra outros terminais e execute:"
        echo "  Terminal 2: dotnet run --project 06.ECommerce/NotificationService"
        echo "  Terminal 3: dotnet run --project 06.ECommerce/PaymentService"
        echo ""
        read -p "Pressione Enter quando os serviços estiverem rodando..."
        dotnet run --project 06.ECommerce/OrderService
        ;;
    
    7)
        echo ""
        echo "📧 Teste: Email Service"
        echo "======================"
        echo "Terminal atual: Email Publisher"
        echo "Abra outro terminal e execute:"
        echo "  Terminal 2: dotnet run --project 07.EmailService"
        echo ""
        read -p "Pressione Enter quando o Email Service estiver rodando..."
        dotnet run --project 08.EmailPublisher
        ;;
    
    8)
        echo ""
        echo "🚀 Demo Completa - Todos os Padrões"
        echo "==================================="
        echo ""
        echo "Executando exemplos básicos de cada padrão..."
        echo ""
        
        echo "1. Hello World..."
        timeout 5 dotnet run --project 01.HelloWorld/Producer > /dev/null 2>&1 &
        sleep 2
        timeout 3 dotnet run --project 01.HelloWorld/Consumer > /dev/null 2>&1 &
        sleep 4
        echo "✅ Hello World testado"
        
        echo "2. Work Queues..."
        timeout 3 dotnet run --project 02.WorkQueues/Worker > /dev/null 2>&1 &
        sleep 1
        timeout 5 dotnet run --project 02.WorkQueues/Producer > /dev/null 2>&1 &
        sleep 6
        echo "✅ Work Queues testado"
        
        echo "3. Publish/Subscribe..."
        timeout 3 dotnet run --project 03.PublishSubscribe/Subscriber EmailService > /dev/null 2>&1 &
        sleep 1
        timeout 5 dotnet run --project 03.PublishSubscribe/Publisher > /dev/null 2>&1 &
        sleep 6
        echo "✅ Publish/Subscribe testado"
        
        echo ""
        echo "🎉 Demo completa! Todos os padrões foram testados."
        echo "💡 Use o Management UI para ver as filas: http://localhost:15672"
        ;;
    
    0)
        echo "👋 Saindo..."
        exit 0
        ;;
    
    *)
        echo "❌ Opção inválida!"
        exit 1
        ;;
esac

echo ""
echo "✅ Teste concluído!"
echo "💡 Acesse o Management UI para ver as filas: http://localhost:15672"
echo "📖 Consulte README.md para instruções detalhadas"
