FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Monitoring.Data/Monitoring.Data.csproj src/Monitoring.Data/
COPY src/Monitoring.Api/Monitoring.Api.csproj src/Monitoring.Api/
RUN dotnet restore src/Monitoring.Api/Monitoring.Api.csproj
COPY src/Monitoring.Data/ src/Monitoring.Data/
COPY src/Monitoring.Api/ src/Monitoring.Api/
RUN dotnet publish src/Monitoring.Api/Monitoring.Api.csproj -c Release -o /out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
USER root
RUN mkdir -p /data && chown ${APP_UID}:${APP_UID} /data
COPY --from=build /out/ ./
USER ${APP_UID}
ENV ApiListenAny=true ApiPort=8080 DatabasePath=/data/monitoring.db
EXPOSE 8080
ENTRYPOINT ["dotnet", "Monitoring.Api.dll"]
