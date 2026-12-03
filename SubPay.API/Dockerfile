# ==========================================
# ESTÁGIO 1: Imagem Base de Execução (Leve)
# ==========================================
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER app
WORKDIR /app
EXPOSE 8080

# ==========================================
# ESTÁGIO 2: Compilação com SDK (Pesado, será descartado!)
# ==========================================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# O TRUQUE DE CACHE: Copia apenas os .csproj primeiro para fazer cache do NuGet
COPY ["SubPay.API/SubPay.API.csproj", "SubPay.API/"]
COPY ["SubPay.Core/SubPay.Core.csproj", "SubPay.Core/"]
COPY ["SubPay.Infrastructure/SubPay.Infrastructure.csproj", "SubPay.Infrastructure/"]
RUN dotnet restore "SubPay.API/SubPay.API.csproj"

# Agora copia o resto do código fonte e compila
COPY . .
WORKDIR "/src/SubPay.API"
RUN dotnet publish "SubPay.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# ==========================================
# ESTÁGIO 3: Imagem Final de Produção (Limpa e Segura!)
# ==========================================
FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SubPay.API.dll"]