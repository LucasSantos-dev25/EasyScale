# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/EasyScale.Api/EasyScale.Api.csproj src/EasyScale.Api/
RUN dotnet restore src/EasyScale.Api/EasyScale.Api.csproj

COPY src/EasyScale.Api/ src/EasyScale.Api/
RUN dotnet publish src/EasyScale.Api/EasyScale.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish ./

USER $APP_UID

ENTRYPOINT ["dotnet", "EasyScale.Api.dll"]
