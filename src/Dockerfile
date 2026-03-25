# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY MetrumCopilotChartSkillComplete/src/MetrumCopilotChartSkill/MetrumCopilotChartSkill.csproj MetrumCopilotChartSkillComplete/src/MetrumCopilotChartSkill/
RUN dotnet restore MetrumCopilotChartSkillComplete/src/MetrumCopilotChartSkill/MetrumCopilotChartSkill.csproj

COPY . .

RUN dotnet publish MetrumCopilotChartSkillComplete/src/MetrumCopilotChartSkill/MetrumCopilotChartSkill.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "MetrumCopilotChartSkill.dll"]