FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY src/Booking/Booking.csproj src/Booking/
COPY src/TicketCapacity/Protos/ src/TicketCapacity/Protos/
RUN dotnet restore src/Booking/Booking.csproj

COPY src/Booking/ src/Booking/
RUN dotnet publish src/Booking/Booking.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5055
ENTRYPOINT ["dotnet", "Booking.dll"]