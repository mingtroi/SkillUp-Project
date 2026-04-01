# ============================
# STAGE 1: Build
# ============================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution file (assuming repo root contains SkillUp.Api folder)
COPY SkillUp.Api/SkillUp.Api.sln .

# Copy project files (for dependency restoration)
COPY SkillUp.Api/SkillUp.Api/SkillUp.Api/SkillUp.Api.csproj SkillUp.Api/SkillUp.Api/SkillUp.Api/
COPY SkillUp.Api/SkillUp.Application/SkillUp.Application.csproj SkillUp.Api/SkillUp.Application/
COPY SkillUp.Api/SkillUp.Domain/SkillUp.Domain.csproj SkillUp.Api/SkillUp.Domain/
COPY SkillUp.Api/SkillUp.Infrastructure/SkillUp.Infrastructure.csproj SkillUp.Api/SkillUp.Infrastructure/

# Restore dependencies
RUN dotnet restore SkillUp.Api/SkillUp.Api.sln

# Copy all source files
COPY SkillUp.Api/SkillUp.Api/ SkillUp.Api/SkillUp.Api/
COPY SkillUp.Api/SkillUp.Application/ SkillUp.Api/SkillUp.Application/
COPY SkillUp.Api/SkillUp.Domain/ SkillUp.Api/SkillUp.Domain/
COPY SkillUp.Api/SkillUp.Infrastructure/ SkillUp.Api/SkillUp.Infrastructure/

# Build
WORKDIR /src/SkillUp.Api/SkillUp.Api/SkillUp.Api
RUN dotnet build -c Release -o /app/build

# ============================
# STAGE 2: Publish
# ============================
FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

# ============================
# STAGE 3: Runtime
# ============================
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Set non-root user
RUN adduser --disabled-password --gecos "" appuser
USER appuser

# Copy publish output
COPY --from=publish /app/publish .

EXPOSE 8080

ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "SkillUp.Api.dll"]
