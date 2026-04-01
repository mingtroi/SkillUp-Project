# ============================
# STAGE 1: Build
# ============================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution file
COPY SkillUp.Api/SkillUp.Api.sln .

# Copy project files (for dependency restoration)
# Solution file expects: SkillUp.Api\SkillUp.Api.csproj (relative to solution)
# So we copy to match solution file structure
COPY SkillUp.Api/SkillUp.Api/SkillUp.Api.csproj SkillUp.Api/SkillUp.Api.csproj
COPY SkillUp.Api/SkillUp.Application/SkillUp.Application.csproj SkillUp.Application/SkillUp.Application.csproj
COPY SkillUp.Api/SkillUp.Domain/SkillUp.Domain.csproj SkillUp.Domain/SkillUp.Domain.csproj
COPY SkillUp.Api/SkillUp.Infrastructure/SkillUp.Infrastructure.csproj SkillUp.Infrastructure/SkillUp.Infrastructure.csproj

# Restore dependencies (solution file is at root after COPY)
RUN dotnet restore SkillUp.Api.sln

# Copy all source files (maintain structure as expected by solution file)
COPY SkillUp.Api/SkillUp.Api/ SkillUp.Api/
COPY SkillUp.Api/SkillUp.Application/ SkillUp.Application/
COPY SkillUp.Api/SkillUp.Domain/ SkillUp.Domain/
COPY SkillUp.Api/SkillUp.Infrastructure/ SkillUp.Infrastructure/

# Build (solution expects SkillUp.Api\SkillUp.Api.csproj, so path is SkillUp.Api/)
WORKDIR /src/SkillUp.Api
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

