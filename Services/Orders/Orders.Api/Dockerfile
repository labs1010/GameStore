FROM mcr.microsoft.com/dotnet/sdk:9.0.308 AS build
WORKDIR /src
COPY ["global.json", "./"]
COPY ["Directory.Build.props", "./"]
COPY ["Platform.Caching/Platform.Caching.csproj", "Platform.Caching/"]
COPY ["Platform.EventBus/Platform.EventBus.csproj", "Platform.EventBus/"]
COPY ["Platform.Security/Platform.Security.csproj", "Platform.Security/"]
COPY ["Platform.ServiceDefaults/Platform.ServiceDefaults.csproj", "Platform.ServiceDefaults/"]
COPY ["Services/Orders/Orders.Api/Orders.Api.csproj", "Services/Orders/Orders.Api/"]
COPY ["Services/Orders/Orders.Bll/Orders.Bll.csproj", "Services/Orders/Orders.Bll/"]
COPY ["Services/Orders/Orders.Dal/Orders.Dal.csproj", "Services/Orders/Orders.Dal/"]
COPY ["Services/Orders/Orders.Domain/Orders.Domain.csproj", "Services/Orders/Orders.Domain/"]
RUN dotnet restore "Services/Orders/Orders.Api/Orders.Api.csproj"
COPY . .
RUN dotnet build "Services/Orders/Orders.Api/Orders.Api.csproj" -c Release --no-restore
FROM build AS publish
RUN dotnet publish "Services/Orders/Orders.Api/Orders.Api.csproj" -c Release --no-restore -o /app/publish /p:UseAppHost=false
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080 8081
USER app
ENTRYPOINT ["dotnet", "Orders.Api.dll"]
