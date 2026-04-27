using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.DirectoryServices.AccountManagement;
using Taskplanner.Core.Entities;
using Taskplanner.Core.Interfaces;

namespace Taskplanner.Infrastructure.LDAP;

public class LdapService : ILdapService
{
    private readonly IConfiguration _config;
    private readonly ILogger<LdapService> _logger;

    public LdapService(
        IConfiguration config,
        ILogger<LdapService> logger)
    {
        _config = config;
        _logger = logger;
    }

    private string Domain =>
        _config["ADSettings:Domain"] ?? throw new Exception("AD Domain missing");

    public Task<LdapUser?> AuthenticateAsync(string username, string password)
    {
        try
        {
            using var context =
                new PrincipalContext(ContextType.Domain, Domain);

            bool valid = context.ValidateCredentials(username, password);

            if (!valid)
                return Task.FromResult<LdapUser?>(null);

            var user = UserPrincipal.FindByIdentity(
                context,
                IdentityType.SamAccountName,
                username);

            if (user == null)
                return Task.FromResult<LdapUser?>(null);

            return Task.FromResult<LdapUser?>(new LdapUser
            {
                Uid = user.SamAccountName ?? "",
                DisplayName = user.DisplayName ?? user.Name ?? "",
                Email = user.EmailAddress ?? "",
                Department = "",
                Title = ""
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AD login failed");
            return Task.FromResult<LdapUser?>(null);
        }
    }

    public Task<List<LdapUser>> SearchUsersAsync(string term)
    {
        var users = new List<LdapUser>();

        try
        {
            using var context =
                new PrincipalContext(ContextType.Domain, Domain);

            using var searcher =
                new PrincipalSearcher(new UserPrincipal(context));

            users = searcher.FindAll()
                .OfType<UserPrincipal>()
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.DisplayName) &&
                    x.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase) &&
                    x.DistinguishedName != null &&
                    (
                        x.DistinguishedName.Contains("OU=MEAI-IND", StringComparison.OrdinalIgnoreCase) ||
                        x.DistinguishedName.Contains("OU=MEAI-SAN", StringComparison.OrdinalIgnoreCase)
                    ))
                .Take(20)
                .Select(x => new LdapUser
                {
                    Uid = x.SamAccountName ?? "",
                    DisplayName = x.DisplayName ?? "",
                    Email = x.EmailAddress ?? ""
                })
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AD Search failed");
        }

        return Task.FromResult(users);
    }

    public Task<List<LdapUser>> GetAllUsersAsync()
        => SearchUsersAsync("");

    public Task<LdapUser?> GetUserByUidAsync(string uid)
        => AuthenticateAsync(uid, "");
}