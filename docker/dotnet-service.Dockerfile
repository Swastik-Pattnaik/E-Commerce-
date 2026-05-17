FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG SERVICE_NAME
WORKDIR /src
COPY backend/ ./backend/
RUN dotnet restore backend/${SERVICE_NAME}/*.csproj
RUN dotnet publish backend/${SERVICE_NAME}/*.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
ENTRYPOINT ["sh", "-c", "app=$(basename \"$(find . -maxdepth 1 -name '*.runtimeconfig.json' | head -n 1)\" .runtimeconfig.json); dotnet \"${app}.dll\""]
