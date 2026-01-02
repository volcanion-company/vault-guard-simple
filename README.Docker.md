# VaultGuard Docker Deployment Guide

## Giới thiệu

Guide này hướng dẫn triển khai VaultGuard API sử dụng Docker với database đã có sẵn trong một network khác.

## Yêu cầu

- Docker Engine 20.10+
- Docker Compose 2.0+
- Database PostgreSQL đang chạy trong một Docker network khác
- Redis (được tự động tạo trong docker-compose)

## Cấu trúc Files

- `Dockerfile` - Multi-stage build cho VaultGuard API
- `docker-compose.yml` - Cấu hình deployment cơ bản
- `docker-compose.external-db.yml` - Cấu hình cho database external (khuyên dùng)
- `.env.example` - Template file environment variables
- `.dockerignore` - Loại trừ files không cần thiết trong build

## Cấu hình Database Network

### Bước 1: Kiểm tra network hiện có

Kiểm tra tên network mà database đang sử dụng:

```bash
docker network ls
```

Xem chi tiết network và containers đang kết nối:

```bash
docker network inspect <network-name>
```

### Bước 2: Lấy thông tin database container

Tìm tên hoặc hostname của database container:

```bash
docker ps | grep postgres
# hoặc
docker inspect <database-container-name> | grep -A 10 Networks
```

## Deployment

### Option 1: Sử dụng docker-compose.external-db.yml (Khuyên dùng)

1. **Tạo file .env từ template:**

```bash
cp .env.example .env
```

2. **Chỉnh sửa file .env:**

```env
# Thông tin database - Thay đổi host thành tên container của database
DB_CONNECTION_STRING=Host=postgres-container-name;Port=5432;Database=vaultguard;Username=postgres;Password=your_password

# JWT Secret (generate random string ít nhất 64 ký tự)
JWT_SECRET_KEY=your-very-long-and-secure-jwt-secret-key-at-least-64-characters-long

# Tên network của database
EXTERNAL_DB_NETWORK_NAME=postgres-network

# Redis (nếu có password)
REDIS_PASSWORD=your_redis_password

# Environment
ASPNETCORE_ENVIRONMENT=Production
LOG_LEVEL=Information

# CORS
ALLOWED_ORIGIN_0=http://localhost:3000
ALLOWED_ORIGIN_1=https://yourdomain.com
```

3. **Build và chạy:**

```bash
docker-compose -f docker-compose.external-db.yml up -d
```

### Option 2: Sử dụng docker-compose.yml

Chỉnh sửa trực tiếp trong file `docker-compose.yml`:

1. Thay đổi `your-existing-database-network-name` thành tên network thực tế
2. Cập nhật connection string với thông tin database
3. Chạy:

```bash
docker-compose up -d
```

## Chạy Database Migrations

Sau khi containers đã chạy, cần apply migrations:

```bash
# Vào container API
docker exec -it vaultguard-api bash

# Chạy migrations
dotnet ef database update --project /app/VaultGuard.Api.dll

# Hoặc từ host machine (cần .NET SDK)
docker-compose -f docker-compose.external-db.yml exec vaultguard-api \
  dotnet ef database update
```

## Kiểm tra Health

```bash
# Check container status
docker-compose -f docker-compose.external-db.yml ps

# Check logs
docker-compose -f docker-compose.external-db.yml logs -f vaultguard-api

# Test health endpoint
curl http://localhost:5000/health
```

## Networking Details

### Kết nối giữa containers

Container VaultGuard API sẽ tham gia 2 networks:
1. `vaultguard-network` (internal) - để kết nối với Redis
2. `external-db-network` (external) - để kết nối với PostgreSQL

### Connection String Examples

Nếu database container tên là `postgres-db` trong network `db-network`:

```
Host=postgres-db;Port=5432;Database=vaultguard;Username=postgres;Password=password
```

Nếu database trên host machine (không phải container):

```
Host=host.docker.internal;Port=5432;Database=vaultguard;Username=postgres;Password=password
```

## Quản lý

### Xem logs

```bash
# Tất cả services
docker-compose -f docker-compose.external-db.yml logs -f

# Chỉ API
docker-compose -f docker-compose.external-db.yml logs -f vaultguard-api

# Chỉ Redis
docker-compose -f docker-compose.external-db.yml logs -f redis
```

### Stop services

```bash
docker-compose -f docker-compose.external-db.yml stop
```

### Restart services

```bash
docker-compose -f docker-compose.external-db.yml restart
```

### Remove containers (giữ volumes)

```bash
docker-compose -f docker-compose.external-db.yml down
```

### Remove containers và volumes

```bash
docker-compose -f docker-compose.external-db.yml down -v
```

## Troubleshooting

### Không kết nối được database

1. Kiểm tra network:
```bash
docker network inspect external-db-network
```

2. Kiểm tra xem cả 2 containers có trong cùng network:
```bash
docker inspect vaultguard-api | grep -A 20 Networks
docker inspect <database-container> | grep -A 20 Networks
```

3. Test kết nối từ trong container:
```bash
docker exec -it vaultguard-api bash
apt-get update && apt-get install -y postgresql-client
psql -h postgres-container-name -U postgres -d vaultguard
```

### Port conflicts

Nếu port 5000 hoặc 6379 đã được sử dụng, thay đổi trong docker-compose:

```yaml
ports:
  - "5001:8080"  # Thay vì 5000:8080
```

### Health check fails

Kiểm tra logs và đảm bảo health endpoint hoạt động:

```bash
docker-compose -f docker-compose.external-db.yml logs vaultguard-api
docker exec -it vaultguard-api curl http://localhost:8080/health
```

## Security Best Practices

1. **Không hardcode secrets** - Luôn dùng environment variables hoặc secrets management
2. **JWT Secret Key** - Generate random string ít nhất 64 ký tự
3. **Database Password** - Dùng password mạnh
4. **Redis Password** - Bật authentication cho Redis trong production
5. **HTTPS** - Sử dụng reverse proxy (nginx/traefik) với SSL certificate

## Production Recommendations

1. Sử dụng Docker secrets hoặc external secrets management
2. Setup reverse proxy với SSL (nginx, traefik, caddy)
3. Configure proper logging và monitoring
4. Setup automated backups cho Redis data
5. Implement proper resource limits:

```yaml
deploy:
  resources:
    limits:
      cpus: '1'
      memory: 1G
    reservations:
      cpus: '0.5'
      memory: 512M
```

## Endpoints

Sau khi deploy thành công:

- API: http://localhost:5000
- Health Check: http://localhost:5000/health
- Swagger/Scalar UI: http://localhost:5000/scalar/v1
- Metrics: http://localhost:5000/metrics

## Support

Nếu gặp vấn đề, kiểm tra:
1. Container logs
2. Network connectivity
3. Database connection string
4. Environment variables
5. Health check status
