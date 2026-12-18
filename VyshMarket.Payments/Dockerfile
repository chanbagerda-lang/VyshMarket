FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY ["VyshMarket.Payments/VyshMarket.Payments.csproj", "VyshMarket.Payments/"]

RUN dotnet restore "VyshMarket.Payments/VyshMarket.Payments.csproj"

COPY . .

RUN dotnet publish "VyshMarket.Payments/VyshMarket.Payments.csproj" -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0

WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

ENTRYPOINT ["dotnet", "VyshMarket.Payments.dll"]
