# Một Dockerfile dùng chung cho mọi tiến trình .NET của ichiE Shop (microservice G5).
# docker-compose.yml truyền PROJECT (đường dẫn .csproj) và APP_DLL (tên file chạy) cho từng service.
# Ngữ cảnh build = thư mục ichiE_Shop_API (cần cả src/BuildingBlocks dùng chung).

# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG PROJECT
WORKDIR /src
COPY src/ src/
# Bộ đệm gói NuGet dùng chung giữa 6 image (BuildKit) — chỉ tải gói một lần thay vì 6 lần.
RUN --mount=type=cache,id=ichie-nuget,target=/root/.nuget/packages \
    dotnet publish "$PROJECT" -c Release -o /app -p:UseAppHost=false

# ---- chạy ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
# curl cho health check của Docker Compose (gọi /health của chính service).
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
# Thư mục ghi được cho người dùng không phải root: ảnh tải lên, log, thư giả lập (Identity), khóa Data Protection (MVC,
# Identity). Tạo sẵn để volume Docker gắn vào nhận đúng quyền sở hữu.
RUN mkdir -p /app/wwwroot/uploads /app/logs /app/mail-outbox /home/app/.aspnet/DataProtection-Keys \
    && chown -R $APP_UID /app/wwwroot /app/logs /app/mail-outbox /home/app/.aspnet
ARG APP_DLL
ENV APP_DLL=$APP_DLL \
    ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["sh", "-c", "exec dotnet \"$APP_DLL\""]
