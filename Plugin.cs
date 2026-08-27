using ChatInputSoftWrap.Core;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace ChatInputSoftWrap;

public sealed class Plugin : IDalamudPlugin
{
    private readonly IFramework _framework;
    private readonly ChatInputWrapper _wrapper;

    public Plugin(
        IAddonLifecycle addonLifecycle,
        IFramework framework,
        IGameGui gameGui,
        IPluginLog log)
    {
        _framework = framework;
        _wrapper = new ChatInputWrapper(addonLifecycle, gameGui, log);
        _framework.Update += OnFrameworkUpdate;
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        _wrapper.Update();
    }

    public void Dispose()
    {
        _framework.Update -= OnFrameworkUpdate;
        _wrapper.Dispose();
    }
}
