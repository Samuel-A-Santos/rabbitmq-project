#!/bin/bash

# Script para executar os exemplos do RabbitMQ Tutorial

echo "🚀 RabbitMQ Tutorial Examples Runner"
echo "====================================="

# Verificar se .NET está instalado
if ! command -v dotnet &> /dev/null; then
    echo "❌ .NET SDK não encontrado!"
    echo "💡 Execute: ./install-dotnet.sh"
    echo "💡 Ou instale manualmente: https://dotnet.microsoft.com/download"
    exit 1
fi

# Verificar se RabbitMQ está rodando
echo "🔍 Verificando RabbitMQ..."
if ! docker-compose ps | grep -q "rabbitmq.*Up"; then
    echo "⚠️  RabbitMQ não está rodando. Iniciando..."
    docker-compose up -d
    echo "⏳ Aguardando RabbitMQ inicializar (30s)..."
    sleep 30
fi

# Compilar projeto
echo "🔨 Compilando projeto..."
dotnet build
if [ $? -ne 0 ]; then
    echo "❌ Erro na compilação!"
    exit 1
fi

echo "✅ Projeto compilado com sucesso!"
echo ""

# Menu de opções
while true; do
    echo "📚 Escolha um tutorial para executar:"
    echo "1) Hello World (Producer + Consumer)"
    echo "2) Work Queues (Producer + Workers)"
    echo "3) Publish/Subscribe (Publisher + Subscribers)"
    echo "4) Routing (Sender + Receivers)"
    echo "5) Topics (Publisher + Subscribers)"
    echo "6) E-Commerce (Order + Payment + Notification)"
    echo "7) Abrir RabbitMQ Management UI"
    echo "8) Ver logs do RabbitMQ"
    echo "0) Sair"
    echo ""
    read -p "Digite sua escolha (0-8): " choice

    case $choice in
        1)
            echo "🎯 Tutorial 1: Hello World"
            echo "Terminal 1: Consumer (pressione Ctrl+C para parar)"
            echo "Terminal 2: Producer"
            echo ""
            echo "Execute em terminais separados:"
            echo "dotnet run --project 01.HelloWorld/Consumer"
            echo "dotnet run --project 01.HelloWorld/Producer"
            ;;
        2)
            echo "⚙️ Tutorial 2: Work Queues"
            echo "Execute múltiplos workers em terminais separados:"
            echo "dotnet run --project 02.WorkQueues/Worker"
            echo "dotnet run --project 02.WorkQueues/Producer"
            ;;
        3)
            echo "📡 Tutorial 3: Publish/Subscribe"
            echo "Execute subscribers em terminais separados:"
            echo "dotnet run --project 03.PublishSubscribe/Subscriber EmailService"
            echo "dotnet run --project 03.PublishSubscribe/Subscriber SMSService"
            echo "dotnet run --project 03.PublishSubscribe/Publisher"
            ;;
        4)
            echo "🎯 Tutorial 4: Routing"
            echo "Execute receivers com diferentes severidades:"
            echo "dotnet run --project 04.Routing/Receiver info"
            echo "dotnet run --project 04.Routing/Receiver warning error"
            echo "dotnet run --project 04.Routing/Sender"
            ;;
        5)
            echo "🌟 Tutorial 5: Topics"
            echo "Execute subscribers com diferentes patterns:"
            echo 'dotnet run --project 05.Topics/Subscriber "br.*"'
            echo 'dotnet run --project 05.Topics/Subscriber "*.payment.*"'
            echo "dotnet run --project 05.Topics/Publisher"
            ;;
        6)
            echo "🛒 Tutorial 6: E-Commerce"
            echo "Execute serviços em terminais separados:"
            echo "dotnet run --project 06.ECommerce/PaymentService"
            echo "dotnet run --project 06.ECommerce/NotificationService"
            echo "dotnet run --project 06.ECommerce/OrderService"
            ;;
        7)
            echo "🌐 Abrindo RabbitMQ Management UI..."
            open http://localhost:15672
            echo "Usuário: admin | Senha: admin123"
            ;;
        8)
            echo "📋 Logs do RabbitMQ:"
            docker-compose logs -f rabbitmq
            ;;
        0)
            echo "👋 Saindo..."
            break
            ;;
        *)
            echo "❌ Opção inválida!"
            ;;
    esac
    echo ""
    read -p "Pressione Enter para continuar..."
    echo ""
done






