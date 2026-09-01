using ChatInputSoftWrap.Core;
using Dalamud.Plugin;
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

    // Dalamud marshals Dispose onto the framework thread, so blocking here on work that itself
    // needs that thread deadlocks it and the game never finishes shutting down. Teardown is
    // synchronous for that reason; only the constructor, which runs off it, can await.
    public void Dispose() {
        wrapper.Dispose();
        KamiToolKitLibrary.Cleanup();
    }
}
