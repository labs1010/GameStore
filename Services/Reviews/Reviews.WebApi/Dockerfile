FROM mcr.microsoft.com/dotnet/sdk:9.0.308 AS build
WORKDIR /src
COPY ["global.json", "./"]
COPY ["Directory.Build.props", "./"]
COPY ["Platform.Caching/Platform.Caching.csproj", "Platform.Caching/"]
COPY ["Platform.EventBus/Platform.EventBus.csproj", "Platform.EventBus/"]
COPY ["Platform.Security/Platform.Security.csproj", "Platform.Security/"]
COPY ["Platform.ServiceDefaults/Platform.ServiceDefaults.csproj", "Platform.ServiceDefaults/"]
COPY ["Services/Reviews/Reviews.Application/Reviews.Application.csproj", "Services/Reviews/Reviews.Application/"]
COPY ["Services/Reviews/Reviews.Domain/Reviews.Domain.csproj", "Services/Reviews/Reviews.Domain/"]
COPY ["Services/Reviews/Reviews.Infrastructure/Reviews.Infrastructure.csproj", "Services/Reviews/Reviews.Infrastructure/"]
COPY ["Services/Reviews/Reviews.WebApi/Reviews.WebApi.csproj", "Services/Reviews/Reviews.WebApi/"]
RUN dotnet restore "Services/Reviews/Reviews.WebApi/Reviews.WebApi.csproj"
COPY . .
RUN dotnet build "Services/Reviews/Reviews.WebApi/Reviews.WebApi.csproj" -c Release --no-restore
FROM build AS publish
RUN dotnet publish "Services/Reviews/Reviews.WebApi/Reviews.WebApi.csproj" -c Release --no-restore -o /app/publish /p:UseAppHost=false
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080 8081
USER app
ENTRYPOINT ["dotnet", "Reviews.WebApi.dll"]
