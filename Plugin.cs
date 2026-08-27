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

    public void Dispose() {
        wrapper.DisposeAsync().AsTask().GetAwaiter().GetResult();
        KamiToolKitLibrary.Cleanup();
    }
}
