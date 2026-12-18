FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY ["VyshMarket.Gateway/VyshMarket.Gateway.csproj", "VyshMarket.Gateway/"]

RUN dotnet restore "VyshMarket.Gateway/VyshMarket.Gateway.csproj"

COPY . .

RUN dotnet publish "VyshMarket.Gateway/VyshMarket.Gateway.csproj" -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0

WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

ENTRYPOINT ["dotnet", "VyshMarket.Gateway.dll"]
