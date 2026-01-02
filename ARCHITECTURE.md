# VaultGuard Architecture

## Overview

VaultGuard is a secure password management API built with modern security principles and best practices. The system follows Clean Architecture principles with clear separation of concerns.

## Architecture Diagram

```
┌─────────────────────────────────────────────────────────────┐
│                     Client Applications                     │
│              (Web, Mobile, Browser Extensions)              │
└──────────────────────┬──────────────────────────────────────┘
                       │
                       │ HTTPS/TLS
                       │
┌──────────────────────▼──────────────────────────────────────┐
│                      API Gateway                            │
│  • Rate Limiting (Fixed Window)                             │
│  • CORS Configuration                                       │
│  • Request/Response Logging                                 │
│  • Correlation ID Tracking                                  │
└──────────────────────┬──────────────────────────────────────┘
                       │
┌──────────────────────▼──────────────────────────────────────┐
│                 Middleware Pipeline                         │
│  • Exception Handling                                       │
│  • Security Headers (HSTS, CSP, X-Frame-Options)            │
│  • Response Caching                                         │
│  • Cache Invalidation                                       │
│  • JWT Authentication                                       │
│  • Token Blacklist Validation                               │
│  • Authorization                                            │
└──────────────────────┬──────────────────────────────────────┘
                       │
┌──────────────────────▼──────────────────────────────────────┐
│                    Controllers                              │
│  • AuthController (Registration, Login, 2FA, Email)         │
│  • VaultController (CRUD operations)                        │
│  • AuditController (Audit logs)                             │
│  • HealthController (Health checks)                         │
└──────────────────────┬──────────────────────────────────────┘
                       │
┌──────────────────────▼──────────────────────────────────────┐
│                   Service Layer                             │
│  • AuthService (Authentication logic)                       │
│  • SessionService (Token management)                        │
│  • PasswordService (Password operations)                    │
│  • VaultService (Vault management)                          │
│  • AuditService (Audit logging)                             │
│  • EmailService (Email notifications)                       │
└──────────────────────┬──────────────────────────────────────┘
                       │
┌──────────────────────▼──────────────────────────────────────┐
│               Infrastructure Layer                          │
│  • Repositories (Data access)                               │
│  • DbContext (EF Core)                                      │
│  • Caching (Redis)                                          │
│  • Background Services                                      │
└──────────────────────┬──────────────────────────────────────┘
                       │
         ┌─────────────┴─────────────┐
         │                           │
┌────────▼────────┐         ┌────────▼────────┐
│   PostgreSQL    │         │      Redis      │
│   Database      │         │      Cache      │
└─────────────────┘         └─────────────────┘
```

## Project Structure

### VaultGuard.Domain
**Purpose**: Core business entities and domain logic
- `Entities/`: Domain models (User, Vault, AuditLog, RefreshToken)
- `Enums/`: Domain enumerations
- **Dependencies**: None (pure domain layer)

### VaultGuard.Services
**Purpose**: Business logic and application services
- `Auth/`: Authentication and authorization services
- `Vault/`: Vault management services
- `Audit/`: Audit logging services
- `Email/`: Email notification services
- `DTOs/`: Data Transfer Objects
- `Validation/`: FluentValidation validators
- **Dependencies**: Domain

### VaultGuard.Infrastructure
**Purpose**: Data access and external integrations
- `Data/`: EF Core DbContext and migrations
- `Repositories/`: Repository implementations
- `Caching/`: Redis caching implementation
- **Dependencies**: Domain, Services

### VaultGuard.Api
**Purpose**: HTTP API layer
- `Controllers/`: API endpoints
- `Middleware/`: Custom middleware components
- `Configuration/`: Startup configuration
- `Extensions/`: Service registration extensions
- `BackgroundServices/`: Hosted services
- **Dependencies**: All layers

### VaultGuard.Tests
**Purpose**: Unit tests
- Service layer tests
- Repository tests
- Validator tests

### VaultGuard.IntegrationTests
**Purpose**: Integration and API tests
- End-to-end API tests
- Health check tests

## Security Architecture

### Client-Side Security

1. **Master Password Handling**
   - Never transmitted to server
   - Used to derive encryption keys client-side

2. **Key Derivation**
   ```
   Master Password
        |
        v
   Argon2id(masterPassword, email)
        |
        v
   Password Hash (sent to server)
   ```

3. **Vault Encryption**
   - Client generates encryption key
   - Vault data encrypted client-side with AES-256-GCM
   - Only encrypted data sent to server

### Server-Side Security

1. **Password Storage**
   ```
   Password Hash (from client)
        |
        v
   BCrypt(passwordHash, cost=12)
        |
        v
   Stored in Database
   ```

2. **Authentication Flow**
   - JWT tokens for authentication
   - Refresh tokens for session management
   - Token blacklisting for logout/security

3. **Two-Factor Authentication**
   - TOTP-based (RFC 6238)
   - Time-based one-time passwords
   - QR code generation for easy setup

## Data Flow

### Registration Flow

```
Client                          Server
  |                               |
  | 1. Generate keys              |
  | 2. Derive password hash       |
  |                               |
  | POST /auth/register           |
  |------------------------------>|
  |                               | 3. Hash password (BCrypt)
  |                               | 4. Create user record
  |                               | 5. Generate tokens
  |                               |
  | 200 OK (tokens)               |
  |<------------------------------|
  |                               |
```

### Login Flow

```
Client                          Server
  |                               |
  | 1. Derive password hash       |
  |                               |
  | POST /auth/login              |
  |------------------------------>|
  |                               | 2. Verify password
  |                               | 3. Check 2FA status
  |                               | 4. Generate tokens
  |                               |
  | 200 OK (tokens, requires2FA)  |
  |<------------------------------|
  |                               |
  | POST /auth/verify-2fa         |
  |------------------------------>| (if 2FA enabled)
  |                               | 5. Verify TOTP code
  |                               | 6. Generate new tokens
  |                               |
  | 200 OK (tokens)               |
  |<------------------------------|
  |                               |
```

### Vault Storage Flow

```
Client                          Server
  |                               |
  | 1. Encrypt data (AES-256)     |
  |                               |
  | POST /vault                   |
  |------------------------------>|
  |    + encrypted_data           | 2. Validate JWT
  |    + encryption_hint          | 3. Store encrypted data
  |                               | 4. Create audit log
  |                               |
  | 200 OK (vault_id)             |
  |<------------------------------|
  |                               |
```

### Vault Retrieval Flow

```
Client                          Server
  |                               |
  | GET /vault/{id}               |
  |------------------------------>|
  |                               | 1. Validate JWT
  |                               | 2. Check ownership
  |                               | 3. Retrieve encrypted data
  |                               | 4. Create audit log
  |                               |
  | 200 OK (encrypted_data)       |
  |<------------------------------|
  |                               |
  | 2. Decrypt data (AES-256)     |
  |                               |
```

## Database Schema

### Users Table
```sql
CREATE TABLE "Users" (
    "Id" uuid PRIMARY KEY,
    "Email" varchar(256) UNIQUE NOT NULL,
    "EmailVerified" boolean DEFAULT false,
    "PasswordHash" text NOT NULL,
    "EncryptionKeySalt" text NOT NULL,
    "TwoFactorEnabled" boolean DEFAULT false,
    "TwoFactorSecret" text,
    "CreatedAt" timestamp NOT NULL,
    "UpdatedAt" timestamp NOT NULL
);
```

### Vaults Table
```sql
CREATE TABLE "Vaults" (
    "Id" uuid PRIMARY KEY,
    "UserId" uuid NOT NULL,
    "Name" varchar(256) NOT NULL,
    "EncryptedData" text NOT NULL,
    "EncryptionHint" text,
    "IsFavorite" boolean DEFAULT false,
    "CreatedAt" timestamp NOT NULL,
    "UpdatedAt" timestamp NOT NULL,
    "LastAccessedAt" timestamp,
    FOREIGN KEY ("UserId") REFERENCES "Users"("Id")
);
```

### RefreshTokens Table
```sql
CREATE TABLE "RefreshTokens" (
    "Id" uuid PRIMARY KEY,
    "UserId" uuid NOT NULL,
    "Token" text NOT NULL,
    "ExpiresAt" timestamp NOT NULL,
    "CreatedAt" timestamp NOT NULL,
    "CreatedByIp" varchar(45),
    "RevokedAt" timestamp,
    "RevokedByIp" varchar(45),
    FOREIGN KEY ("UserId") REFERENCES "Users"("Id")
);
```

### AuditLogs Table
```sql
CREATE TABLE "AuditLogs" (
    "Id" uuid PRIMARY KEY,
    "UserId" uuid,
    "Action" varchar(100) NOT NULL,
    "EntityType" varchar(100),
    "EntityId" uuid,
    "Details" text,
    "IpAddress" varchar(45),
    "UserAgent" text,
    "Timestamp" timestamp NOT NULL,
    FOREIGN KEY ("UserId") REFERENCES "Users"("Id")
);
```

## Resilience Patterns

### Circuit Breaker (Polly)

**Database Resilience**
- Retry: 3 attempts with exponential backoff
- Circuit Breaker: Opens after 50% failure rate
- Timeout: 30 seconds

**HTTP Resilience**
- Retry: 2 attempts with exponential backoff
- Circuit Breaker: Opens after 50% failure rate
- Timeout: 10 seconds

**Redis Resilience**
- Retry: 2 attempts
- Circuit Breaker: Opens after 70% failure rate (cache-tolerant)
- Timeout: 5 seconds

### Retry Strategy

```
Attempt 1: Immediate
Attempt 2: Wait 2^1 = 2 seconds
Attempt 3: Wait 2^2 = 4 seconds
```

## Caching Strategy

### Response Caching
- **Vault List**: 10 seconds
- **Vault Details**: 10 seconds
- **Cache Invalidation**: Automatic on POST/PUT/DELETE/PATCH

### Redis Caching
- Token blacklist
- Session data
- Rate limiting counters

## Monitoring & Observability

### Structured Logging (Serilog)
- Console output for development
- File output with daily rotation (30 days retention)
- Correlation ID tracking across requests
- Sensitive data exclusion (Authorization headers, Cookies)

### Health Checks
- **Liveness**: `/health/live` - Basic app availability
- **Readiness**: `/health/ready` - Database and cache connectivity
- **Full Check**: `/health` - All dependencies

### Metrics (OpenTelemetry)
- Request duration
- Response status codes
- Database query performance
- Cache hit/miss rates
- Prometheus scraping endpoint

## API Versioning

- **URL Segment**: `/v{version}/auth/login`
- **Header**: `X-Api-Version: 1.0`
- **Query String**: `?api-version=1.0`
- **Default Version**: 1.0

## Rate Limiting

### Authentication Endpoints
- 5 requests per minute per IP
- No queue
- 429 Too Many Requests on limit exceeded

### General API Endpoints
- 100 requests per minute per IP
- Queue up to 10 requests
- 429 Too Many Requests on limit exceeded

## Background Services

### AuditLogBackgroundService
- Processes audit logs asynchronously
- Batch processing for performance
- In-memory channel for buffering

### SessionCleanupService
- Runs hourly
- Removes expired refresh tokens
- Cleans up revoked sessions

## Deployment Considerations

### Environment Variables
```bash
ConnectionStrings__DefaultConnection=Host=...;Database=...;Username=...;Password=...
ConnectionStrings__Redis=redis-host:6379
Jwt__SecretKey=<64+ character secret>
Jwt__Issuer=VaultGuard
Jwt__Audience=VaultGuard.Clients
SMTP__Host=smtp.example.com
SMTP__Port=587
SMTP__Username=noreply@example.com
SMTP__Password=<smtp_password>
```

### Docker Deployment
```yaml
services:
  api:
    image: vaultguard:latest
    ports:
      - "5000:8080"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
    depends_on:
      - postgres
      - redis
  
  postgres:
    image: postgres:16
    environment:
      POSTGRES_DB: vaultguard
      POSTGRES_USER: vaultguard
      POSTGRES_PASSWORD: <secure_password>
  
  redis:
    image: redis:7-alpine
```

### Kubernetes Deployment
- Use ConfigMaps for non-sensitive config
- Use Secrets for sensitive data (JWT keys, DB passwords)
- Health checks: liveness and readiness probes
- Horizontal Pod Autoscaling based on CPU/memory
- Persistent volumes for PostgreSQL

## Security Best Practices

1. **Never trust client input** - Always validate and sanitize
2. **Use HTTPS everywhere** - TLS 1.2+ required
3. **Implement rate limiting** - Prevent abuse and DoS
4. **Log security events** - Audit trail for compliance
5. **Encrypt sensitive data** - At rest and in transit
6. **Use strong cryptography** - BCrypt for passwords, AES-256 for data
7. **Implement CORS properly** - Whitelist specific origins
8. **Set security headers** - HSTS, CSP, X-Frame-Options
9. **Keep dependencies updated** - Regular security patches
10. **Follow principle of least privilege** - Minimal permissions

## Performance Optimization

1. **Database Indexing**
   - User email (unique)
   - Vault userId + name
   - RefreshToken token
   - AuditLog userId + timestamp

2. **Caching Strategy**
   - Response caching for GET requests
   - Redis for session data
   - In-memory caching for configuration

3. **Async Operations**
   - All I/O operations are async
   - Background processing for audit logs
   - Non-blocking database queries

4. **Connection Pooling**
   - Database connection pooling (EF Core default)
   - Redis connection multiplexing

## Future Enhancements

- [ ] Multi-tenancy support
- [ ] Vault sharing with other users
- [ ] File attachment encryption
- [ ] Biometric authentication support
- [ ] WebAuthn/FIDO2 integration
- [ ] Password strength analytics
- [ ] Breach detection integration
- [ ] Mobile SDK for iOS/Android
- [ ] Browser extension
- [ ] Self-hosted deployment guide
