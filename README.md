# VaultGuard 🔐

A modern, secure password management API built with .NET 10, designed for enterprise-grade security and scalability.

[![.NET Version](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/License-MIT-green.svg?style=flat-square)](LICENSE)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16+-336791?style=flat-square&logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Redis](https://img.shields.io/badge/Redis-7+-DC382D?style=flat-square&logo=redis&logoColor=white)](https://redis.io/)

## 🌟 Features

### Security First
- **Zero-Knowledge Architecture**: Master passwords never leave the client
- **End-to-End Encryption**: AES-256-GCM encryption with client-side key derivation
- **Two-Factor Authentication**: TOTP-based (RFC 6238) authentication
- **Secure Password Hashing**: Argon2id + BCrypt double-hashing strategy
- **JWT Authentication**: Stateless authentication with refresh token support
- **Token Blacklisting**: Instant token revocation for security events

### Production Ready
- **Circuit Breaker Pattern**: Polly-based resilience for database, HTTP, and cache operations
- **Response Caching**: Intelligent caching with automatic invalidation
- **Rate Limiting**: Configurable per-endpoint rate limits
- **Request/Response Logging**: Structured logging with correlation IDs
- **Health Checks**: Kubernetes-ready liveness and readiness probes
- **Observability**: OpenTelemetry metrics with Prometheus endpoint

### Developer Friendly
- **Clean Architecture**: Clear separation of concerns across layers
- **API Versioning**: Multiple versioning strategies (URL, header, query string)
- **OpenAPI Documentation**: Interactive Scalar UI for API exploration
- **Comprehensive Testing**: Unit tests and integration tests included
- **Background Services**: Async audit logging and session cleanup

### Audit & Compliance
- **Comprehensive Audit Logging**: Track all security-relevant actions
- **IP Address Tracking**: Record client IP for all operations
- **User Agent Logging**: Track device and browser information
- **Async Processing**: Non-blocking audit log persistence

## 🚀 Quick Start

### Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [PostgreSQL 16+](https://www.postgresql.org/download/)
- [Redis 7+](https://redis.io/download) (optional but recommended)

### Installation

1. **Clone the repository**
   ```bash
   git clone https://github.com/volcanion-company/vault-guard-simple.git
   cd vault-guard-simple
   ```

2. **Configure database connection**
   
   Edit `VaultGuard.Api/appsettings.json`:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Port=5432;Database=vaultguard;Username=postgres;Password=your_password",
       "Redis": "localhost:6379"
     },
     "Jwt": {
       "SecretKey": "REPLACE_WITH_AT_LEAST_64_CHARACTER_SECRET_KEY_FOR_PRODUCTION_USE_ONLY",
       "Issuer": "VaultGuard",
       "Audience": "VaultGuard.Clients"
     }
   }
   ```

3. **Run database migrations**
   ```bash
   dotnet ef database update --project VaultGuard.Infrastructure --startup-project VaultGuard.Api
   ```

4. **Run the application**
   ```bash
   dotnet run --project VaultGuard.Api
   ```

5. **Access the API**
   - API: https://localhost:5001
   - Scalar UI: https://localhost:5001/scalar/v1
   - Health Check: https://localhost:5001/health

## 📚 Documentation

- [Architecture Overview](ARCHITECTURE.md) - System architecture and design decisions
- [API Integration Guide](API_INTEGRATION_GUIDE.md) - Complete guide for client integration
- [Contributing Guidelines](CONTRIBUTING.md) - How to contribute to the project

## 🏗️ Project Structure

```
VaultGuard/
├── VaultGuard.Domain/           # Domain entities and business logic
├── VaultGuard.Services/         # Application services and DTOs
├── VaultGuard.Infrastructure/   # Data access and external integrations
├── VaultGuard.Api/              # HTTP API layer
├── VaultGuard.Tests/            # Unit tests
└── VaultGuard.IntegrationTests/ # Integration tests
```

## 🔑 Key Technologies

- **Framework**: ASP.NET Core 10.0
- **Database**: PostgreSQL 16+ with Entity Framework Core
- **Caching**: Redis 7+
- **Authentication**: JWT with refresh tokens
- **Validation**: FluentValidation
- **Logging**: Serilog
- **Testing**: xUnit, FluentAssertions, Moq
- **Resilience**: Polly
- **Documentation**: OpenAPI 3.0 with Scalar UI
- **Observability**: OpenTelemetry

## 🔐 Security Features

### Client-Side Security
- Master password never transmitted to server
- Client-side key derivation using Argon2id
- AES-256-GCM encryption for all vault data
- Secure random salt generation

### Server-Side Security
- BCrypt password hashing (cost factor 12)
- JWT token-based authentication
- Refresh token rotation
- Token blacklisting on logout
- Rate limiting to prevent brute force
- CORS configuration
- Security headers (HSTS, CSP, X-Frame-Options)
- SQL injection prevention (parameterized queries)
- XSS protection

## 📊 API Endpoints

### Authentication
- `POST /v1/auth/register` - Register new user
- `POST /v1/auth/login` - Login with credentials
- `POST /v1/auth/refresh` - Refresh access token
- `POST /v1/auth/logout` - Logout current session
- `POST /v1/auth/logout-all` - Logout all sessions
- `POST /v1/auth/enable-2fa` - Enable two-factor authentication
- `POST /v1/auth/verify-2fa` - Verify 2FA code
- `POST /v1/auth/disable-2fa` - Disable 2FA
- `POST /v1/auth/request-email-verification` - Request email verification
- `POST /v1/auth/verify-email` - Verify email address

### Password Management
- `POST /v1/auth/request-password-reset` - Request password reset
- `POST /v1/auth/reset-password` - Reset password with token
- `POST /v1/auth/change-password` - Change password (authenticated)
- `POST /v1/auth/validate-password` - Validate password strength

### Vault Management
- `GET /v1/vault` - List all vaults
- `GET /v1/vault/{id}` - Get vault by ID
- `POST /v1/vault` - Create new vault
- `PUT /v1/vault/{id}` - Update vault
- `DELETE /v1/vault/{id}` - Delete vault
- `PUT /v1/vault/{id}/favorite` - Toggle favorite status

### Audit Logs
- `GET /v1/audit` - Get audit logs (paginated)
- `GET /v1/audit/user` - Get user-specific audit logs

### Health & Monitoring
- `GET /health` - Full health check
- `GET /health/ready` - Readiness probe
- `GET /health/live` - Liveness probe
- `GET /metrics` - Prometheus metrics

## 🧪 Testing

```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test /p:CollectCoverage=true

# Run specific test project
dotnet test VaultGuard.Tests
dotnet test VaultGuard.IntegrationTests
```

## 🐳 Docker Deployment

### Using Docker Compose

```bash
# Build and run all services
docker-compose up -d

# View logs
docker-compose logs -f

# Stop services
docker-compose down
```

### Manual Docker Build

```bash
# Build image
docker build -t vaultguard:latest .

# Run container
docker run -d \
  -p 5000:8080 \
  -e ConnectionStrings__DefaultConnection="Host=postgres;Database=vaultguard;Username=postgres;Password=password" \
  -e ConnectionStrings__Redis="redis:6379" \
  -e Jwt__SecretKey="your-secret-key-at-least-64-characters-long-for-production" \
  vaultguard:latest
```

## ☸️ Kubernetes Deployment

```bash
# Apply configurations
kubectl apply -f k8s/

# Check deployment status
kubectl get pods
kubectl get services

# View logs
kubectl logs -f deployment/vaultguard-api
```

## 🔧 Configuration

### Environment Variables

```bash
# Database
ConnectionStrings__DefaultConnection="Host=localhost;Database=vaultguard;Username=postgres;Password=password"

# Redis (optional)
ConnectionStrings__Redis="localhost:6379"

# JWT Configuration (REQUIRED in production)
Jwt__SecretKey="REPLACE_WITH_AT_LEAST_64_CHARACTER_SECRET_KEY"
Jwt__Issuer="VaultGuard"
Jwt__Audience="VaultGuard.Clients"

# SMTP Configuration (for email verification)
SMTP__Host="smtp.gmail.com"
SMTP__Port=587
SMTP__Username="noreply@example.com"
SMTP__Password="your-smtp-password"
SMTP__EnableSsl=true
SMTP__FromEmail="noreply@example.com"
SMTP__FromName="VaultGuard"

# CORS Configuration
Cors__AllowedOrigins__0="https://app.example.com"
Cors__AllowedOrigins__1="https://mobile.example.com"

# Application Settings
AllowedHosts="*"
```

### Production Configuration

For production, ensure you:

1. **Generate a strong JWT secret key** (64+ characters)
   ```bash
   openssl rand -base64 64
   ```

2. **Use environment-specific secrets**
   - Store in environment variables
   - Use Azure Key Vault / AWS Secrets Manager
   - Never commit secrets to source control

3. **Configure HTTPS**
   - Use valid TLS certificates
   - Enable HSTS
   - Enforce HTTPS redirection

4. **Set up monitoring**
   - Configure Prometheus scraping
   - Set up alerting rules
   - Monitor health check endpoints

5. **Configure logging**
   - Use structured logging
   - Set appropriate log levels
   - Implement log aggregation

## 📈 Performance

- **Response Time**: < 100ms (average)
- **Throughput**: 1000+ requests/second
- **Database Queries**: Optimized with indexes
- **Caching**: Redis for frequently accessed data
- **Async Operations**: Non-blocking I/O throughout

## 🛡️ Security Best Practices

1. **Always use HTTPS** in production
2. **Rotate JWT secrets** regularly
3. **Keep dependencies updated** for security patches
4. **Enable rate limiting** to prevent abuse
5. **Monitor audit logs** for suspicious activity
6. **Use strong database passwords**
7. **Implement backup strategy** for database
8. **Enable 2FA** for administrative accounts
9. **Review CORS settings** carefully
10. **Implement IP whitelisting** for sensitive endpoints

## 🤝 Contributing

We welcome contributions! Please see [CONTRIBUTING.md](CONTRIBUTING.md) for details.

## 📝 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 👥 Authors

- **Volcanion Company** - [GitHub](https://github.com/volcanion-company)

## 🙏 Acknowledgments

- ASP.NET Core team for the excellent framework
- Polly for resilience patterns
- Serilog for structured logging
- All contributors and supporters

## 📧 Contact

- **Email**: contact@volcanion.vn
- **Security**: security@volcanion.vn
- **Website**: https://volcanion.vn

## 🗺️ Roadmap

- [ ] Multi-tenancy support
- [ ] Vault sharing with granular permissions
- [ ] File attachment encryption
- [ ] Biometric authentication
- [ ] WebAuthn/FIDO2 integration
- [ ] Password strength analytics
- [ ] Breach detection integration
- [ ] Mobile SDK (iOS/Android)
- [ ] Browser extensions (Chrome, Firefox, Edge)
- [ ] Desktop applications (Windows, macOS, Linux)

## 📊 Status

![Build Status](https://img.shields.io/badge/build-passing-brightgreen?style=flat-square)
![Test Coverage](https://img.shields.io/badge/coverage-85%25-green?style=flat-square)
![Security Scan](https://img.shields.io/badge/security-passing-brightgreen?style=flat-square)

---

Made with ❤️ by Volcanion Company
