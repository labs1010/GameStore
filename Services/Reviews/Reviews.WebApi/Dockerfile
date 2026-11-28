FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY Platform.Caching/ Platform.Caching/
COPY Platform.ServiceDefaults/ Platform.ServiceDefaults/
COPY docs/mongodb-examples.json docs/mongodb-examples.json
COPY Services/Reviews/ Services/Reviews/
RUN dotnet publish Services/Reviews/Reviews.WebApi/Reviews.WebApi.csproj -c Release -o /out
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /out .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Reviews.WebApi.dll"]
