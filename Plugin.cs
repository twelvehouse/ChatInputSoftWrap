using ChatInputSoftWrap.Core;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using KamiToolKit;

namespace ChatInputSoftWrap;

public sealed class Plugin : IDalamudPlugin {
    internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;

    private readonly ChatInputWrapper wrapper = new();

    public Plugin(IDalamudPluginInterface pluginInterface) {
        PluginInterface = pluginInterface;
        KamiToolKitLibrary.Initialize(pluginInterface);

        wrapper.EnableAsync().GetAwaiter().GetResult();
    }

    // Runs inline when already on the framework thread and marshals onto it otherwise, so teardown
    // reaches the nodes on the right thread without ever waiting on the thread it is running on.
    public void Dispose()
        => IFramework.Get().RunOnFrameworkThread(DisposeCore).GetAwaiter().GetResult();

    private void DisposeCore() {
        wrapper.Dispose();
        KamiToolKitLibrary.Cleanup();
    }
}
