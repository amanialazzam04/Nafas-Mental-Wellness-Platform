using Nafas.Data;

namespace Nafas.Services.AiDevelopment;

// Explicit opt-in for the existing, marked therapist demonstration database only.
public sealed class DemoAiDevelopmentGate
{
    public SyntheticDatabaseGuard? Guard { get; }
    public bool Enabled => Guard is not null;

    public DemoAiDevelopmentGate(IHostEnvironment environment, IConfiguration config, string connection)
    {
        if (!config.GetValue<bool>("DemoAiDevelopment:Enabled")) return;
        if (!environment.IsEnvironment("NafasDemo") ||
            !config.GetValue<bool>("NafasDemo:TherapistSandbox") ||
            config["Payment:Mode"] != "Demo" ||
            !config.GetValue<bool>("OllamaFoundation:Enabled") ||
            !DemoDatabasePolicy.IsTherapistConnection(connection))
            throw new InvalidOperationException("AI requires the marked isolated therapist demo and local provider.");
        Guard = new SyntheticDatabaseGuard(DemoDatabasePolicy.TherapistDatabase);
    }
}
