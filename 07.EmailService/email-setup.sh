#!/bin/bash

# Script para configurar variáveis de ambiente para o Email Service

echo "📧 Configuração do Email Service"
echo "================================"

echo ""
echo "Este script ajuda você a configurar o envio de emails reais."
echo "Você pode usar Gmail, Outlook, ou qualquer provedor SMTP."
echo ""

# Gmail
echo "🔧 Para usar Gmail:"
echo "1. Acesse: https://myaccount.google.com/security"
echo "2. Habilite 'Verificação em 2 etapas'"
echo "3. Crie uma 'Senha de app' para este aplicativo"
echo "4. Use a senha de app (não sua senha normal)"
echo ""

# Outlook
echo "🔧 Para usar Outlook/Hotmail:"
echo "1. Acesse: https://account.live.com/proofs/manage"
echo "2. Habilite 'Verificação em 2 etapas'"
echo "3. Crie uma 'Senha de app'"
echo ""

# Configuração
echo "📝 Configure as variáveis de ambiente:"
echo ""

read -p "📧 Seu email: " email
read -p "🔑 Senha (ou senha de app): " -s password
echo ""
read -p "📛 Seu nome (opcional): " name

if [ -z "$name" ]; then
    name="RabbitMQ Tutorial"
fi

# Detectar provedor
if [[ $email == *"@gmail.com"* ]]; then
    smtp_server="smtp.gmail.com"
    smtp_port="587"
elif [[ $email == *"@outlook.com"* ]] || [[ $email == *"@hotmail.com"* ]] || [[ $email == *"@live.com"* ]]; then
    smtp_server="smtp-mail.outlook.com"
    smtp_port="587"
else
    echo "🔧 Provedor não detectado automaticamente."
    read -p "SMTP Server: " smtp_server
    read -p "SMTP Port (587): " smtp_port
    if [ -z "$smtp_port" ]; then
        smtp_port="587"
    fi
fi

# Criar arquivo .env
cat > .env << EOF
# Email Service Configuration
EMAIL_USERNAME=$email
EMAIL_PASSWORD=$password
FROM_EMAIL=$email
FROM_NAME=$name
SMTP_SERVER=$smtp_server
SMTP_PORT=$smtp_port
EOF

echo ""
echo "✅ Configuração salva em .env"
echo ""
echo "🚀 Para executar:"
echo "   source .env"
echo "   dotnet run --project 07.EmailService"
echo ""
echo "⚠️  IMPORTANTE:"
echo "   - Nunca compartilhe seu arquivo .env"
echo "   - Use senhas de app, não senhas normais"
echo "   - Teste com poucos emails primeiro"






