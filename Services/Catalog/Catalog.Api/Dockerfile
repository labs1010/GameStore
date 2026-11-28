FROM mcr.microsoft.com/dotnet/sdk:9.0.308 AS build
WORKDIR /src
COPY ["global.json", "./"]
COPY ["Directory.Build.props", "./"]
COPY ["Platform.Caching/Platform.Caching.csproj", "Platform.Caching/"]
COPY ["Platform.EventBus/Platform.EventBus.csproj", "Platform.EventBus/"]
COPY ["Platform.Security/Platform.Security.csproj", "Platform.Security/"]
COPY ["Platform.ServiceDefaults/Platform.ServiceDefaults.csproj", "Platform.ServiceDefaults/"]
COPY ["Services/Catalog/Catalog.Api/Catalog.Api.csproj", "Services/Catalog/Catalog.Api/"]
COPY ["Services/Catalog/Catalog.Bll/Catalog.Bll.csproj", "Services/Catalog/Catalog.Bll/"]
COPY ["Services/Catalog/Catalog.Dal/Catalog.Dal.csproj", "Services/Catalog/Catalog.Dal/"]
COPY ["Services/Catalog/Catalog.Domain/Catalog.Domain.csproj", "Services/Catalog/Catalog.Domain/"]
RUN dotnet restore "Services/Catalog/Catalog.Api/Catalog.Api.csproj"
COPY . .
RUN dotnet build "Services/Catalog/Catalog.Api/Catalog.Api.csproj" -c Release --no-restore
FROM build AS publish
RUN dotnet publish "Services/Catalog/Catalog.Api/Catalog.Api.csproj" -c Release --no-restore -o /app/publish /p:UseAppHost=false
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080 8081
USER app
ENTRYPOINT ["dotnet", "Catalog.Api.dll"]
