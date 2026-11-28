FROM mcr.microsoft.com/dotnet/sdk:9.0.308 AS build
WORKDIR /src
COPY ["global.json", "./"]
COPY ["Directory.Build.props", "./"]
COPY ["Platform.Aggregator/Platform.Aggregator.csproj", "Platform.Aggregator/"]
COPY ["Platform.Caching/Platform.Caching.csproj", "Platform.Caching/"]
COPY ["Platform.Security/Platform.Security.csproj", "Platform.Security/"]
COPY ["Platform.ServiceDefaults/Platform.ServiceDefaults.csproj", "Platform.ServiceDefaults/"]
RUN dotnet restore "Platform.Aggregator/Platform.Aggregator.csproj"
COPY . .
RUN dotnet build "Platform.Aggregator/Platform.Aggregator.csproj" -c Release --no-restore
FROM build AS publish
RUN dotnet publish "Platform.Aggregator/Platform.Aggregator.csproj" -c Release --no-restore -o /app/publish /p:UseAppHost=false
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080 8081
USER app
ENTRYPOINT ["dotnet", "Platform.Aggregator.dll"]
