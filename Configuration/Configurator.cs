using Reloaded.Mod.Interfaces;

namespace P5RPC.Bgm.PhantomOverRoyalDaysRedux.Configuration;

public class Configurator : IConfiguratorV3
{
    private IUpdatableConfigurable[]? _configurations;

    public string? ModFolder { get; private set; }
    public string? ConfigFolder { get; private set; }
    public ConfiguratorContext Context { get; private set; }
    public IUpdatableConfigurable[] Configurations => _configurations ??= CreateConfigurations();

    public Configurator() { }
    public Configurator(string configDirectory) => ConfigFolder = configDirectory;

    private IUpdatableConfigurable[] CreateConfigurations()
    {
        IUpdatableConfigurable[] configurations =
        {
            Configurable<Config>.FromFile(Path.Combine(ConfigFolder ?? throw new InvalidOperationException("Config directory is not set."), "Config.json"), "Default Config")
        };

        for (int i = 0; i < configurations.Length; i++)
        {
            int index = i;
            configurations[i].ConfigurationUpdated += updated => configurations[index] = updated;
        }

        return configurations;
    }

    public TType GetConfiguration<TType>(int index) => (TType)Configurations[index];
    public void SetModDirectory(string modDirectory) => ModFolder = modDirectory;
    public void SetConfigDirectory(string configDirectory) => ConfigFolder = configDirectory;
    public void SetContext(in ConfiguratorContext context) => Context = context;
    public void Migrate(string oldDirectory, string newDirectory) { }
    public IConfigurable[] GetConfigurations() => Configurations;
    public bool TryRunCustomConfiguration() => false;
}
