FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props .editorconfig ./
COPY core/Domain/*.csproj core/Domain/
COPY core/Application/*.csproj core/Application/
COPY apps/db/*.csproj apps/db/
COPY apps/integrations/*.csproj apps/integrations/
COPY apps/api/*.csproj apps/api/
RUN dotnet restore apps/api/Ridgeline.Api.csproj
COPY core core
COPY apps apps
RUN dotnet publish apps/api/Ridgeline.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# Writable by any user id, because Compose runs the container as the host user.
RUN mkdir -p /var/lib/ridgeline && chmod 0777 /var/lib/ridgeline
USER app
ENV ASPNETCORE_HTTP_PORTS=5080
EXPOSE 5080
ENTRYPOINT ["dotnet", "Ridgeline.Api.dll"]
