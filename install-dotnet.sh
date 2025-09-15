#!/bin/bash

# Script para instalar .NET 8 SDK no macOS

echo "🚀 Instalando .NET 8 SDK no macOS..."

# Verificar se o Homebrew está instalado
if ! command -v brew &> /dev/null; then
    echo "❌ Homebrew não encontrado. Instalando Homebrew primeiro..."
    /bin/bash -c "$(curl -fsSL https://raw.githubusercontent.com/Homebrew/install/HEAD/install.sh)"
fi

# Instalar .NET 8 via Homebrew
echo "📦 Instalando .NET 8 SDK via Homebrew..."
brew install --cask dotnet

# Ou alternativamente, instalar via download direto:
echo ""
echo "🔄 Alternativa: Download direto da Microsoft"
echo "1. Acesse: https://dotnet.microsoft.com/download"
echo "2. Baixe o .NET 8 SDK para macOS"
echo "3. Execute o instalador .pkg"

# Verificar instalação
echo ""
echo "✅ Verificando instalação..."
if command -v dotnet &> /dev/null; then
    echo "🎉 .NET instalado com sucesso!"
    dotnet --version
    echo ""
    echo "📚 Agora você pode compilar o projeto:"
    echo "   dotnet build"
    echo "   dotnet run --project 01.HelloWorld/Producer"
else
    echo "❌ .NET não foi instalado corretamente"
    echo "💡 Tente reiniciar o terminal ou usar o instalador manual"
fi






