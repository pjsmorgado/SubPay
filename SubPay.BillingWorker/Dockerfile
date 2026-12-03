FROM mcr.microsoft.com/dotnet/runtime:8.0 AS base
USER app
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["SubPay.BillingWorker/SubPay.BillingWorker.csproj", "SubPay.BillingWorker/"]
COPY ["SubPay.Core/SubPay.Core.csproj", "SubPay.Core/"]
RUN dotnet restore "SubPay.BillingWorker/SubPay.BillingWorker.csproj"

COPY . .
WORKDIR "/src/SubPay.BillingWorker"
RUN dotnet publish "SubPay.BillingWorker.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SubPay.BillingWorker.dll"]