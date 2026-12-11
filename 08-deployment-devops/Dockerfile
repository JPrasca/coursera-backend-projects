# Etapa 1: Build y publicación
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY OrderFlow.API/OrderFlow.API.csproj OrderFlow.API/
RUN dotnet restore OrderFlow.API/OrderFlow.API.csproj

COPY OrderFlow.API/ OrderFlow.API/
RUN dotnet publish OrderFlow.API/OrderFlow.API.csproj -c Release -o /app/publish --no-restore

# Etapa 2: Runtime ligero y seguro (usuario no-root)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN mkdir -p /app/data && chown -R app:app /app
USER app

ENV ASPNETCORE_URLS=http://+:8080 \
    ConnectionStrings__OrderFlowDb="Data Source=/app/data/orderflow.db"

EXPOSE 8080

COPY --from=build --chown=app:app /app/publish .

HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
  CMD curl -fsS http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "OrderFlow.API.dll"]
