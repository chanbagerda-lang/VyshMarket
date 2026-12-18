FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY ["VyshMarket.Orders/VyshMarket.Orders.csproj", "VyshMarket.Orders/"]

RUN dotnet restore "VyshMarket.Orders/VyshMarket.Orders.csproj"

COPY . .

RUN dotnet publish "VyshMarket.Orders/VyshMarket.Orders.csproj" -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0

WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

ENTRYPOINT ["dotnet", "VyshMarket.Orders.dll"]
