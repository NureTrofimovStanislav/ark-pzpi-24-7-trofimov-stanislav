FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Monitoring.IoT.Client/Monitoring.IoT.Client.csproj src/Monitoring.IoT.Client/
RUN dotnet restore src/Monitoring.IoT.Client/Monitoring.IoT.Client.csproj
COPY src/Monitoring.IoT.Client/ src/Monitoring.IoT.Client/
RUN dotnet publish src/Monitoring.IoT.Client/Monitoring.IoT.Client.csproj -c Release -o /out --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app
COPY --from=build /out/ ./
USER ${APP_UID}
ENTRYPOINT ["dotnet", "Monitoring.IoT.Client.dll"]
