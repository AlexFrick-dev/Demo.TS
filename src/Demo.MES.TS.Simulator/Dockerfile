# Симулятор OPC UA стенда. Сборка — из папки проекта:
#   docker build -t ts-stand-simulator .
# Сертификат сервера создаётся при первом старте в /app/pki и живёт до пересоздания контейнера.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Demo.MES.TS.Simulator.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app .
EXPOSE 4841
ENTRYPOINT ["dotnet", "Demo.MES.TS.Simulator.dll"]
