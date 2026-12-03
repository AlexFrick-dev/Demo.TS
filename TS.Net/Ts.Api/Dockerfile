FROM node:24-alpine AS ui-build
WORKDIR /src/TS.Net/UI
COPY TS.Net/UI/package*.json ./
RUN npm ci
COPY TS.Net/UI/ ./
COPY doc/presentation/stage-two/overview.svg /src/doc/presentation/stage-two/overview.svg
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS publish
WORKDIR /src
COPY TS.Net/ ./TS.Net/
RUN dotnet publish TS.Net/Ts.Api/Ts.Api.csproj -c Release -o /app/publish
COPY --from=ui-build /src/TS.Net/Ts.Api/wwwroot/ /app/publish/wwwroot/

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=publish /app/publish/ ./
ENTRYPOINT ["dotnet", "Ts.Api.dll"]
