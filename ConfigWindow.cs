using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace ChatInputSoftWrap;

public sealed class ConfigWindow : Window {
    private readonly Configuration configuration;

    public ConfigWindow(Configuration configuration) : base("Chat Input Soft Wrap") {
        this.configuration = configuration;

        SizeConstraints = new WindowSizeConstraints {
            MinimumSize = new Vector2(420.0f, 0.0f),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };

        SizeCondition = ImGuiCond.FirstUseEver;
        Size = new Vector2(420.0f, 0.0f);
    }

    public override void Draw() {
        var lineMovement = configuration.ArrowKeyLineMovement;

        if (ImGui.Checkbox("Disable arrow key input history, enable up/down caret movement in the input area", ref lineMovement)) {
            configuration.ArrowKeyLineMovement = lineMovement;
            configuration.Save();
        }
    }
}
