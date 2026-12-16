# Build and publish with the SDK image, then run on the smaller ASP.NET runtime image.
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Restore first so this layer is reused until the project file changes.
COPY LeafLine.csproj ./
RUN dotnet restore LeafLine.csproj

COPY . .
RUN dotnet publish LeafLine.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app

# Listen on HTTP port 8080 inside the container. Compose maps it to the host.
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .

# The base image provides a non-root user named "app".
USER app
ENTRYPOINT ["dotnet", "LeafLine.dll"]
