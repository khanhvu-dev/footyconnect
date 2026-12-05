using FootyConnect.Application.Abstractions;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.Domain.Repositories;
using FootyConnect.Infrastructure.ConfigurationOptions;
using Microsoft.Extensions.Options;

namespace FootyConnect.WebAPI.Data;

public sealed class DbSeeder(
    IUserRepository userRepository,
    IRepository<User, Guid> repository,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    IOptions<AdminOptions> adminOptions,
    ILogger<DbSeeder> logger)
{
    private readonly IUserRepository _userRepository = userRepository;
    private readonly IRepository<User, Guid> _repository = repository;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly AdminOptions _adminOptions = adminOptions.Value;
    private readonly ILogger<DbSeeder> _logger = logger;

    public async Task SeedAdminUserAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_adminOptions.Email)
            || string.IsNullOrWhiteSpace(_adminOptions.InitialPassword))
        {
            _logger.LogWarning(
                "Admin seeding skipped: 'Admin:Email' and 'Admin:InitialPassword' must be configured (e.g. via user secrets).");
            return;
        }

        User? existingUser = await _userRepository.GetByEmailAsync(_adminOptions.Email, cancellationToken);
        if (existingUser is not null)
        {
            _logger.LogInformation(
                "Admin seeding skipped: user with email '{Email}' already exists.",
                _adminOptions.Email);
            return;
        }

        var adminUser = new User
        {
            Email = _adminOptions.Email,
            PasswordHash = _passwordHasher.Hash(_adminOptions.InitialPassword),
            UserRole = UserRole.Admin,
            Name = "Administrator"
        };

        await _repository.AddAsync(adminUser, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Seeded initial admin user with email '{Email}'.", adminUser.Email);
    }
}