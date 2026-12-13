namespace Source191.Cader.Ports;

/// <summary>User configuration (config.json): <see cref="UserConfig.Missing"/> when there is no file or it cannot be read.</summary>
public interface IUserConfig
{
    Task<UserConfig> ReadConfigAsync();

    Task WriteConfigAsync(UserConfig config);

    /// <summary>Whether config.json is there but cannot be read, which <see cref="ReadConfigAsync"/> answers as missing too.</summary>
    Task<bool> ConfigUnreadableAsync();
}