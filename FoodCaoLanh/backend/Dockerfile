# Stage 1: Build & Publish (.NET 10 SDK Alpine - tối ưu cache tầng .csproj)
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

COPY FoodCaoLanh.Domain/FoodCaoLanh.Domain.csproj FoodCaoLanh.Domain/
COPY FoodCaoLanh.Application/FoodCaoLanh.Application.csproj FoodCaoLanh.Application/
COPY FoodCaoLanh.Infrastructure/FoodCaoLanh.Infrastructure.csproj FoodCaoLanh.Infrastructure/
COPY FoodCaoLanh.Api/FoodCaoLanh.Api.csproj FoodCaoLanh.Api/
RUN dotnet restore FoodCaoLanh.Api/FoodCaoLanh.Api.csproj

COPY FoodCaoLanh.Domain/ FoodCaoLanh.Domain/
COPY FoodCaoLanh.Application/ FoodCaoLanh.Application/
COPY FoodCaoLanh.Infrastructure/ FoodCaoLanh.Infrastructure/
COPY FoodCaoLanh.Api/ FoodCaoLanh.Api/
RUN dotnet publish FoodCaoLanh.Api/FoodCaoLanh.Api.csproj -c Release -o /app/publish --no-restore

# Stage 2: Minimal Non-Root Alpine Runtime (< 200 MB theo chuẩn CodeLab IN4211 Chương 6)
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
WORKDIR /app

RUN apk add --no-cache icu-libs wget
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false \
    ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=5s --start-period=15s --retries=5 \
  CMD wget -q --spider http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "FoodCaoLanh.Api.dll"]
