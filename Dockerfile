# Build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build

WORKDIR /src

COPY CasinoBot.csproj ./

RUN dotnet restore

COPY . .

RUN dotnet publish \
    -c Release \
    -o /app/publish \
    --no-restore


# Runtime
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime

WORKDIR /app

COPY config.json /app/config.json

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "CasinoBot.dll"]