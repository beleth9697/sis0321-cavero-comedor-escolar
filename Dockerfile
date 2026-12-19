# syntax=docker/dockerfile:1

# ----------------------------------------------------------------------------
# Etapa 1: restauración y publicación
# ----------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar solo los archivos de proyecto para reutilizar la caché de restauración
# cuando cambie el código pero no las dependencias.
COPY src/Comedor.Domain/Comedor.Domain.csproj src/Comedor.Domain/
COPY src/Comedor.Application/Comedor.Application.csproj src/Comedor.Application/
COPY src/Comedor.Infrastructure/Comedor.Infrastructure.csproj src/Comedor.Infrastructure/
COPY src/Comedor.Migrations/Comedor.Migrations.csproj src/Comedor.Migrations/
COPY src/Comedor.Api/Comedor.Api.csproj src/Comedor.Api/

RUN dotnet restore src/Comedor.Api/Comedor.Api.csproj

# Copiar el código y publicar en Release sin volver a restaurar.
COPY src/ src/
RUN dotnet publish src/Comedor.Api/Comedor.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# ----------------------------------------------------------------------------
# Etapa 2: ejecución
# ----------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_RUNNING_IN_CONTAINER=true

EXPOSE 8080

COPY --from=build /app/publish .

# Ejecutar con el usuario sin privilegios incluido en la imagen.
USER $APP_UID

ENTRYPOINT ["dotnet", "Comedor.Api.dll"]
