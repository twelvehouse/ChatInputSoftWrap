using ChatInputSoftWrap.Core;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using KamiToolKit;

namespace ChatInputSoftWrap;

public sealed class Plugin : IDalamudPlugin {
    internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;

    private readonly ChatInputWrapper wrapper;
    private readonly WindowSystem windowSystem = new("ChatInputSoftWrap");
    private readonly ConfigWindow configWindow;

    public Plugin(IDalamudPluginInterface pluginInterface) {
        PluginInterface = pluginInterface;
        KamiToolKitLibrary.Initialize(pluginInterface);

        var configuration = Configuration.Load();

        wrapper = new ChatInputWrapper(configuration);
        configWindow = new ConfigWindow(configuration);

        windowSystem.AddWindow(configWindow);

        pluginInterface.UiBuilder.Draw += windowSystem.Draw;
        pluginInterface.UiBuilder.OpenConfigUi += configWindow.Toggle;
        pluginInterface.UiBuilder.OpenMainUi += configWindow.Toggle;

        wrapper.EnableAsync().GetAwaiter().GetResult();
    }

    // Runs inline when already on the framework thread and marshals onto it otherwise, so teardown
    // reaches the nodes on the right thread without ever waiting on the thread it is running on.
    public void Dispose() {
        PluginInterface.UiBuilder.Draw -= windowSystem.Draw;
        PluginInterface.UiBuilder.OpenConfigUi -= configWindow.Toggle;
        PluginInterface.UiBuilder.OpenMainUi -= configWindow.Toggle;

        windowSystem.RemoveAllWindows();

        IFramework.Get().RunOnFrameworkThread(DisposeCore).GetAwaiter().GetResult();
    }

    private void DisposeCore() {
        wrapper.Dispose();
        KamiToolKitLibrary.Cleanup();
    }
}
