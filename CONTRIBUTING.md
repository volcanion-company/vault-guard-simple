# Contributing to VaultGuard

First off, thank you for considering contributing to VaultGuard! It's people like you that make VaultGuard such a great tool.

## Code of Conduct

This project and everyone participating in it is governed by our Code of Conduct. By participating, you are expected to uphold this code. Please report unacceptable behavior to security@volcanion.vn.

## How Can I Contribute?

### Reporting Bugs

Before creating bug reports, please check the existing issues as you might find out that you don't need to create one. When you are creating a bug report, please include as many details as possible:

* **Use a clear and descriptive title**
* **Describe the exact steps to reproduce the problem**
* **Provide specific examples to demonstrate the steps**
* **Describe the behavior you observed and what behavior you expected**
* **Include screenshots if possible**
* **Include your environment details** (OS, .NET version, database version)

### Suggesting Enhancements

Enhancement suggestions are tracked as GitHub issues. When creating an enhancement suggestion, please include:

* **Use a clear and descriptive title**
* **Provide a step-by-step description of the suggested enhancement**
* **Provide specific examples to demonstrate the steps**
* **Describe the current behavior and the expected behavior**
* **Explain why this enhancement would be useful**

### Security Vulnerabilities

**DO NOT** open an issue for security vulnerabilities. Please email security@volcanion.vn with:

* Description of the vulnerability
* Steps to reproduce
* Potential impact
* Suggested fix (if any)

We take security seriously and will respond promptly.

## Development Process

### Getting Started

1. **Fork the repository**
   ```bash
   git clone https://github.com/volcanion-company/vault-guard-simple.git
   cd vault-guard-simple
   ```

2. **Set up your development environment**
   ```bash
   # Install .NET 10.0 SDK
   dotnet --version
   
   # Install PostgreSQL 16+
   # Install Redis 7+
   
   # Restore packages
   dotnet restore
   ```

3. **Configure your development settings**
   ```bash
   cd VaultGuard.Api
   cp appsettings.json appsettings.Development.json
   # Edit appsettings.Development.json with your local settings
   ```

4. **Run database migrations**
   ```bash
   dotnet ef database update --project VaultGuard.Infrastructure --startup-project VaultGuard.Api
   ```

5. **Run the application**
   ```bash
   dotnet run --project VaultGuard.Api
   ```

### Branching Strategy

We follow the Git Flow branching model:

* `main` - Production-ready code
* `develop` - Integration branch for features
* `feature/*` - New features
* `bugfix/*` - Bug fixes
* `hotfix/*` - Critical production fixes
* `release/*` - Release preparation

### Making Changes

1. **Create a new branch**
   ```bash
   git checkout -b feature/your-feature-name develop
   ```

2. **Make your changes**
   * Write clean, maintainable code
   * Follow the existing code style
   * Add unit tests for new functionality
   * Update documentation as needed

3. **Commit your changes**
   ```bash
   git add .
   git commit -m "feat: add amazing feature"
   ```
   
   Use conventional commits:
   * `feat:` - New feature
   * `fix:` - Bug fix
   * `docs:` - Documentation changes
   * `style:` - Code style changes (formatting, etc.)
   * `refactor:` - Code refactoring
   * `test:` - Adding or updating tests
   * `chore:` - Maintenance tasks

4. **Push to your fork**
   ```bash
   git push origin feature/your-feature-name
   ```

5. **Create a Pull Request**
   * Provide a clear description of the changes
   * Reference any related issues
   * Ensure all tests pass
   * Request review from maintainers

### Code Style Guidelines

#### C# Coding Standards

* Use C# 12 features appropriately
* Follow Microsoft's C# Coding Conventions
* Use meaningful variable and method names
* Keep methods small and focused (single responsibility)
* Use async/await for I/O operations
* Add XML documentation comments for public APIs

**Example:**
```csharp
/// <summary>
/// Retrieves a vault by its unique identifier.
/// </summary>
/// <param name="vaultId">The unique identifier of the vault.</param>
/// <param name="cancellationToken">Cancellation token.</param>
/// <returns>The vault if found, null otherwise.</returns>
public async Task<Vault?> GetVaultByIdAsync(
    Guid vaultId, 
    CancellationToken cancellationToken = default)
{
    return await _context.Vaults
        .FirstOrDefaultAsync(v => v.Id == vaultId, cancellationToken);
}
```

#### Project Structure

* **Domain**: Pure business logic, no dependencies
* **Services**: Application services, depends on Domain
* **Infrastructure**: Data access, depends on Domain and Services
* **Api**: HTTP API, depends on all layers

#### Naming Conventions

* **Classes**: PascalCase (e.g., `UserService`)
* **Interfaces**: IPascalCase (e.g., `IVaultRepository`)
* **Methods**: PascalCase (e.g., `GetUserByIdAsync`)
* **Parameters**: camelCase (e.g., `userId`)
* **Private fields**: _camelCase (e.g., `_dbContext`)
* **Constants**: UPPER_SNAKE_CASE (e.g., `MAX_LOGIN_ATTEMPTS`)

### Testing Guidelines

#### Unit Tests

* Use xUnit for testing framework
* Use FluentAssertions for assertions
* Use Moq for mocking dependencies
* Aim for 80%+ code coverage
* Test edge cases and error conditions

**Example:**
```csharp
[Fact]
public async Task GetVaultById_ShouldReturnVault_WhenExists()
{
    // Arrange
    var vaultId = Guid.NewGuid();
    var userId = Guid.NewGuid();
    var expectedVault = new Vault { Id = vaultId, UserId = userId };
    
    _mockRepository
        .Setup(r => r.GetVaultByIdAsync(vaultId, It.IsAny<CancellationToken>()))
        .ReturnsAsync(expectedVault);
    
    // Act
    var result = await _service.GetVaultByIdAsync(vaultId, userId);
    
    // Assert
    result.Should().NotBeNull();
    result.Id.Should().Be(vaultId);
}
```

#### Integration Tests

* Use WebApplicationFactory for API tests
* Use in-memory database or test containers
* Test complete workflows
* Clean up test data after each test

**Example:**
```csharp
[Fact]
public async Task Register_ShouldCreateUser_WhenValidRequest()
{
    // Arrange
    var request = new RegisterRequest
    {
        Email = "test@example.com",
        PasswordHash = "hashed_password",
        EncryptionKeySalt = "salt"
    };
    
    // Act
    var response = await _client.PostAsJsonAsync("/v1/auth/register", request);
    
    // Assert
    response.StatusCode.Should().Be(HttpStatusCode.OK);
    var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
    result.Should().NotBeNull();
    result!.AccessToken.Should().NotBeNullOrEmpty();
}
```

### Running Tests

```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover

# Run specific test project
dotnet test VaultGuard.Tests

# Run specific test
dotnet test --filter "FullyQualifiedName~GetVaultById_ShouldReturnVault_WhenExists"
```

### Database Migrations

When making database schema changes:

1. **Create a migration**
   ```bash
   dotnet ef migrations add YourMigrationName --project VaultGuard.Infrastructure --startup-project VaultGuard.Api
   ```

2. **Review the migration**
   * Check the generated migration file
   * Ensure Up() and Down() methods are correct
   * Test on a local database

3. **Apply the migration**
   ```bash
   dotnet ef database update --project VaultGuard.Infrastructure --startup-project VaultGuard.Api
   ```

### Documentation

* Update README.md for user-facing changes
* Update ARCHITECTURE.md for architectural changes
* Update API_INTEGRATION_GUIDE.md for API changes
* Add XML comments for public APIs
* Update inline comments for complex logic

## Pull Request Process

1. **Ensure all tests pass**
   ```bash
   dotnet test
   ```

2. **Update documentation**
   * README.md
   * ARCHITECTURE.md
   * API documentation
   * Inline code comments

3. **Follow the PR template**
   * Description of changes
   * Type of change (feature, bugfix, etc.)
   * Testing performed
   * Related issues

4. **Wait for code review**
   * Address reviewer feedback
   * Make requested changes
   * Keep the PR updated with develop branch

5. **PR Approval**
   * At least one maintainer approval required
   * All CI checks must pass
   * No merge conflicts

## Code Review Guidelines

### For Reviewers

* Be respectful and constructive
* Focus on the code, not the person
* Ask questions rather than make demands
* Acknowledge good work
* Be timely with reviews

### For Contributors

* Respond to feedback promptly
* Don't take criticism personally
* Ask for clarification if needed
* Be open to suggestions

## Development Tools

### Recommended IDE Setup

* **Visual Studio 2022** (17.8+) or **VS Code** with C# extension
* **PostgreSQL** client (pgAdmin, DBeaver)
* **Redis** client (RedisInsight)
* **Postman** or **Insomnia** for API testing

### Useful VS Code Extensions

* C# Dev Kit
* C# Extensions
* REST Client
* Docker
* GitLens

### Useful NuGet Packages

Already included in the project:
* Entity Framework Core
* FluentValidation
* Serilog
* xUnit
* FluentAssertions
* Moq

## Release Process

1. **Create release branch**
   ```bash
   git checkout -b release/v1.0.0 develop
   ```

2. **Update version numbers**
   * Update CHANGELOG.md
   * Update version in .csproj files
   * Update API version if needed

3. **Test release candidate**
   * Run full test suite
   * Perform manual testing
   * Security audit

4. **Merge to main**
   ```bash
   git checkout main
   git merge --no-ff release/v1.0.0
   git tag -a v1.0.0 -m "Version 1.0.0"
   git push origin main --tags
   ```

5. **Merge back to develop**
   ```bash
   git checkout develop
   git merge --no-ff release/v1.0.0
   git push origin develop
   ```

## Community

* **GitHub Discussions**: Ask questions, share ideas
* **Issues**: Bug reports, feature requests
* **Pull Requests**: Code contributions
* **Email**: contact@volcanion.vn for other inquiries

## Recognition

Contributors will be recognized in:
* README.md Contributors section
* Release notes
* Project documentation

## Questions?

Feel free to reach out:
* Open a GitHub Discussion
* Email: dev@volcanion.vn
* Create an issue with the "question" label

Thank you for contributing to VaultGuard! 🔐
