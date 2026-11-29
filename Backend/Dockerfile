# ---------- Etapa 1: compilar y publicar la API ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS compilacion
WORKDIR /src

# Primero solo los archivos de proyecto, para aprovechar la cache de "restore".
COPY global.json NuGet.config Directory.Build.props ./
COPY ComercialNova.Domain/ComercialNova.Domain.csproj ComercialNova.Domain/
COPY ComercialNova.Application/ComercialNova.Application.csproj ComercialNova.Application/
COPY ComercialNova.Infrastructure/ComercialNova.Infrastructure.csproj ComercialNova.Infrastructure/
COPY ComercialNova.Api/ComercialNova.Api.csproj ComercialNova.Api/
RUN dotnet restore ComercialNova.Api/ComercialNova.Api.csproj

COPY . .
RUN dotnet publish ComercialNova.Api/ComercialNova.Api.csproj -c Release -o /publicacion --no-restore

# ---------- Etapa 2: imagen de ejecucion ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=compilacion /publicacion .

ENV ASPNETCORE_URLS=http://+:5080 \
    ASPNETCORE_ENVIRONMENT=Production
EXPOSE 5080

# Usuario sin privilegios incluido en la imagen oficial.
USER app
ENTRYPOINT ["dotnet", "ComercialNova.Api.dll"]
