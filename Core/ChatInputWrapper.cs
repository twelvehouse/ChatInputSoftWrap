using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace ChatInputSoftWrap.Core;

/// <summary>
/// Turns the game's own wrapping on for the chat input, grows the input upwards by the wrapped
/// line count, and shortens the log panel by the same amount so its top edge stays put.
/// </summary>
public sealed unsafe class ChatInputWrapper : IDisposable
{
    private const string AddonName = "ChatLog";
    private const string PanelAddonName = "ChatLogPanel_0";
    private const uint BackgroundNodeId = 17;
    private const uint ImeCandidateNodeId = 4;
    private const uint MaxLine = 10;

    private readonly IAddonLifecycle _addonLifecycle;
    private readonly IGameGui _gameGui;
    private readonly IPluginLog _log;

    private nint _savedFor;
    private uint _savedMaxLine;
    private TextInputFlags2 _savedFlags2;
    private TextFlags _savedTextFlags;
    private float _baseY;
    private ushort _baseComponentHeight;
    private ushort _baseBackgroundHeight;
    private ushort _baseTextHeight;
    private ushort _baseCollisionHeight;
    private float _baseChannelTextY;
    private float _baseCandidateX;
    private float _baseCandidateY;
    private bool _candidateMoved;

    private int _generation;
    private int _logGeneration;
    private nint _logSavedFor;
    private ushort _baseLogWidth;
    private ushort _baseLogHeight;

    private int _appliedDelta;

    public ChatInputWrapper(IAddonLifecycle addonLifecycle, IGameGui gameGui, IPluginLog log)
    {
        _addonLifecycle = addonLifecycle;
        _gameGui = gameGui;
        _log = log;

        _addonLifecycle.RegisterListener(AddonEvent.PostSetup, AddonName, OnAddonSetup);
        _addonLifecycle.RegisterListener(AddonEvent.PreFinalize, AddonName, OnAddonFinalize);
    }

    /// <summary> A rebuilt addon carries stock values again, so the saved copy is stale. </summary>
    private void OnAddonSetup(AddonEvent type, AddonArgs args)
    {
        _savedFor = 0;
        _appliedDelta = 0;
        Update();
    }

    private void OnAddonFinalize(AddonEvent type, AddonArgs args)
    {
        _savedFor = 0;
        _appliedDelta = 0;
    }

    public void Update()
    {
        var addon = GetAddon();
        if (addon == null) return;

        var input = addon->TextInput;
        if (input == null) return;

        var textNode = ((AtkComponentInputBase*)input)->AtkTextNode;
        var ownerNode = GetOwnerNode(input);
        if (textNode == null || ownerNode == null) return;

        Save(addon, input, textNode, ownerNode);
        ApplyFlags(input, textNode);

        ApplyDelta(Measure(textNode));
        UpdateCandidateWindow(input);
    }

    private AddonChatLog* GetAddon() => _gameGui.GetAddonByName<AddonChatLog>(AddonName);

    private AddonChatLogPanel* GetPanel() => _gameGui.GetAddonByName<AddonChatLogPanel>(PanelAddonName);

    private static AtkResNode* GetOwnerNode(AtkComponentTextInput* input)
        => (AtkResNode*)((AtkComponentBase*)input)->OwnerNode;

    private static AtkResNode* GetBackgroundNode(AtkComponentTextInput* input)
        => ((AtkComponentBase*)input)->GetNodeById(BackgroundNodeId);

    private void ApplyFlags(AtkComponentTextInput* input, AtkTextNode* textNode)
    {
        /* WordWrap alone wraps the display. MultiLine on the component would also let the user
           type newlines, which chat cannot send, so it stays off. */
        input->ComponentTextData.Flags2 = _savedFlags2 | TextInputFlags2.WordWrap;
        input->ComponentTextData.MaxLine = MaxLine;
        textNode->TextFlags = _savedTextFlags | TextFlags.WordWrap | TextFlags.MultiLine;
    }

    /// <summary>
    /// Extra height the wrapped text needs beyond the original single line. The measurement is
    /// driven by the node width only, so growing the node does not feed back into it.
    /// </summary>
    private static int Measure(AtkTextNode* textNode)
    {
        ushort width = 0, height = 0;
        textNode->GetTextDrawSize(&width, &height);

        var spacing = Math.Max((ushort)1, textNode->LineSpacing);
        var lines = Math.Clamp((height + spacing / 2) / spacing, 1, (int)MaxLine);
        return (lines - 1) * spacing;
    }

    private void Save(AddonChatLog* addon, AtkComponentTextInput* input, AtkTextNode* textNode, AtkResNode* ownerNode)
    {
        /* A height we did not write means the game rebuilt or resized the addon under us,
           so whatever is there now is the new stock value. */
        var stillOurs = _savedFor == (nint)input &&
                        ownerNode->Height == _baseComponentHeight + _appliedDelta;
        if (stillOurs) return;

        _savedFor = (nint)input;
        _appliedDelta = 0;
        _generation++;
        _savedMaxLine = input->ComponentTextData.MaxLine;
        _savedFlags2 = input->ComponentTextData.Flags2;
        _savedTextFlags = textNode->TextFlags;

        _baseY = ownerNode->Y;
        _baseComponentHeight = ownerNode->Height;
        _baseTextHeight = ((AtkResNode*)textNode)->Height;

        var background = GetBackgroundNode(input);
        _baseBackgroundHeight = background == null ? (ushort)0 : background->Height;

        var collision = (AtkResNode*)((AtkComponentInputBase*)input)->CollisionNode;
        _baseCollisionHeight = collision == null ? (ushort)0 : collision->Height;

        var channelText = (AtkResNode*)addon->CurrentChannelTextNode;
        _baseChannelTextY = channelText == null ? 0 : channelText->Y;

        _log.Debug($"Saved chat input state: MaxLine={_savedMaxLine} Flags2=0x{(byte)_savedFlags2:X2} " +
                   $"TextFlags=0x{(ushort)_savedTextFlags:X4} y={_baseY} h={_baseComponentHeight}");
    }

    private void ApplyDelta(int delta)
    {
        var addon = GetAddon();
        if (addon == null) return;

        var input = addon->TextInput;
        if (input == null) return;

        var ownerNode = GetOwnerNode(input);
        var textNode = (AtkResNode*)((AtkComponentInputBase*)input)->AtkTextNode;
        if (ownerNode == null || textNode == null) return;

        /* Grows upward: the tab row sits directly below at y=284. */
        ownerNode->SetYFloat(_baseY - delta);
        ownerNode->SetHeight((ushort)(_baseComponentHeight + delta));
        textNode->SetHeight((ushort)(_baseTextHeight + delta));

        var background = GetBackgroundNode(input);
        if (background != null) background->SetHeight((ushort)(_baseBackgroundHeight + delta));

        var collision = (AtkResNode*)((AtkComponentInputBase*)input)->CollisionNode;
        if (collision != null) collision->SetHeight((ushort)(_baseCollisionHeight + delta));

        /* The channel name sits at the old top edge and would end up inside the grown box. */
        var channelText = (AtkResNode*)addon->CurrentChannelTextNode;
        if (channelText != null) channelText->SetYFloat(_baseChannelTextY - delta);

        ApplyLogDelta(delta);

        _appliedDelta = delta;
    }

    /// <summary>
    /// The log area is resized through the addon's own SetSize, the same path the resize handle
    /// uses, so the panel lays out its text area, scroll bar and background itself. Patching those
    /// nodes by hand does not hold: the panel owns their geometry and rebuilds it.
    /// </summary>
    private void ApplyLogDelta(int delta)
    {
        var panel = (AtkUnitBase*)GetPanel();
        if (panel == null || panel->RootNode == null) return;

        /* Re-read the stock size only when the chat input itself was re-based, never from a size
           this class wrote, so the saved values cannot drift. */
        if (_logSavedFor != (nint)panel || _logGeneration != _generation)
        {
            _logSavedFor = (nint)panel;
            _logGeneration = _generation;
            _baseLogWidth = panel->RootNode->Width;
            _baseLogHeight = panel->RootNode->Height;
        }

        var height = (ushort)Math.Max(1, _baseLogHeight - delta);
        if (panel->RootNode->Height == height) return;

        panel->SetSize(_baseLogWidth, height);
        RelayoutScrollBar();
    }

    /// <summary>
    /// The panel rebuilds its scroll bar only when the displayable line count it has cached stops
    /// matching what the text node height gives. A log line is 16px and an input line is 14px, so
    /// some steps land on the same count and the thumb keeps the previous travel. Poisoning the
    /// cache makes the panel rebuild on its next update, which is the path that gets it right.
    /// </summary>
    private void RelayoutScrollBar()
    {
        var panel = GetPanel();
        if (panel == null) return;

        var chatText = panel->LogViewer.ChatText;
        if (chatText == null) return;

        /* Offset from the count the panel is about to arrive at, not from the one it holds:
           shrinking raises the count by one, so bumping the held value lands on the new value
           and reads as unchanged. */
        var spacing = Math.Max((ushort)1, chatText->LineSpacing);
        var lines = (ushort)(((AtkResNode*)chatText)->Height / spacing);
        panel->LogViewer.DisplayableLineCount = (ushort)(lines + 1);
    }

    /// <summary>
    /// The game pins the IME candidate list above the top edge of the input, which is far from the
    /// caret once the box is several lines tall. Follow the caret instead.
    /// </summary>
    private void UpdateCandidateWindow(AtkComponentTextInput* input)
    {
        var candidate = ((AtkComponentBase*)input)->GetNodeById(ImeCandidateNodeId);
        if (candidate == null) return;

        if (!candidate->IsVisible())
        {
            _candidateMoved = false;
            return;
        }

        var cursor = ((AtkComponentInputBase*)input)->CursorContainer;
        if (cursor == null) return;

        if (!_candidateMoved)
        {
            _candidateMoved = true;
            _baseCandidateX = candidate->X;
            _baseCandidateY = candidate->Y;
        }

        var ownerNode = GetOwnerNode(input);
        var limit = ownerNode == null ? 0 : ownerNode->Width - candidate->Width;
        var x = Math.Clamp(cursor->X, 0, Math.Max(0, limit));

        candidate->SetPositionFloat(x, cursor->Y - candidate->Height);
    }

    private void RestoreLog()
    {
        if (_logSavedFor == 0) return;

        var panel = (AtkUnitBase*)GetPanel();
        if (panel != null && (nint)panel == _logSavedFor && panel->RootNode != null)
        {
            panel->SetSize(_baseLogWidth, _baseLogHeight);
            RelayoutScrollBar();
        }

        _logSavedFor = 0;
    }

    public void Restore()
    {
        RestoreLog();

        if (_savedFor == 0) return;

        var addon = GetAddon();
        var input = addon == null ? null : addon->TextInput;
        if (input != null && (nint)input == _savedFor)
        {
            var textNode = ((AtkComponentInputBase*)input)->AtkTextNode;
            var ownerNode = GetOwnerNode(input);

            input->ComponentTextData.Flags2 = _savedFlags2;
            input->ComponentTextData.MaxLine = _savedMaxLine;
            if (textNode != null)
            {
                textNode->TextFlags = _savedTextFlags;
                ((AtkResNode*)textNode)->SetHeight(_baseTextHeight);
            }

            if (ownerNode != null)
            {
                ownerNode->SetYFloat(_baseY);
                ownerNode->SetHeight(_baseComponentHeight);
            }

            var background = GetBackgroundNode(input);
            if (background != null) background->SetHeight(_baseBackgroundHeight);

            var collision = (AtkResNode*)((AtkComponentInputBase*)input)->CollisionNode;
            if (collision != null) collision->SetHeight(_baseCollisionHeight);

            var channelText = (AtkResNode*)addon->CurrentChannelTextNode;
            if (channelText != null) channelText->SetYFloat(_baseChannelTextY);

            if (_candidateMoved)
            {
                var candidate = ((AtkComponentBase*)input)->GetNodeById(ImeCandidateNodeId);
                if (candidate != null) candidate->SetPositionFloat(_baseCandidateX, _baseCandidateY);
            }
        }

        _savedFor = 0;
        _appliedDelta = 0;
        _candidateMoved = false;
    }

    public void Dispose()
    {
        _addonLifecycle.UnregisterListener(OnAddonSetup);
        _addonLifecycle.UnregisterListener(OnAddonFinalize);
        Restore();
    }
}
