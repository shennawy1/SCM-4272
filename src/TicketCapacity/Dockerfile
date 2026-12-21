FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY src/TicketCapacity/TicketCapacity.csproj src/TicketCapacity/
RUN dotnet restore src/TicketCapacity/TicketCapacity.csproj

COPY src/TicketCapacity/ src/TicketCapacity/
RUN dotnet publish src/TicketCapacity/TicketCapacity.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5057 5058
ENTRYPOINT ["dotnet", "TicketCapacity.dll"]