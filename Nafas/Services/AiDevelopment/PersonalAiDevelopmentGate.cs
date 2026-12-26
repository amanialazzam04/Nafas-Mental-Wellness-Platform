using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Nafas.Data;

namespace Nafas.Services.AiDevelopment;

// Explicit opt-in for a local synthetic host. Never enables an operational database.
public sealed class PersonalAiDevelopmentGate
{
    public SyntheticDatabaseGuard? Guard { get; }
    public bool Enabled => Guard is not null;

    public PersonalAiDevelopmentGate(IHostEnvironment environment, IConfiguration config, string connection)
    {
        if (!config.GetValue<bool>("PersonalAiDevelopment:Enabled")) return;
        if (config.GetValue<bool>("DemoAiDevelopment:Enabled"))
        {
            Guard = new DemoAiDevelopmentGate(environment, config, connection).Guard;
            return;
        }
        var name = new SqlConnectionStringBuilder(connection).InitialCatalog;
        if (!environment.IsDevelopment() ||
            !Regex.IsMatch(name, @"\ANafasDB_Phase(?:913|914)_Synthetic_[0-9]{8}_[a-f0-9]{8}\z",
                RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)) ||
            !config.GetValue<bool>("OllamaFoundation:Enabled"))
            throw new InvalidOperationException("Personal AI requires an isolated development database and local provider.");
        Guard = new SyntheticDatabaseGuard(name);
    }

    public Task VerifyAsync(NafasDbContext db, CancellationToken ct = default) =>
        Guard?.EnsureAsync(db, ct) ?? throw new InvalidOperationException("Personal AI is disabled.");
}
