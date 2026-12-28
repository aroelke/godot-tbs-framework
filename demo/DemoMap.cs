using System.Linq;
using Godot;
using TbsFramework.Extensions;
using TbsFramework.Scenes.Data;
using TbsFramework.Scenes.Level.Control;
using TbsFramework.Scenes.Level.Events;
using TbsFramework.Scenes.Rendering;
using TbsFramework.UI.Controls.Device;
using TbsFramework.UI.HUD;

namespace TbsFramework.Demo;

/// <summary>Script for the demo map that controls events outside level progression, suc as UI updates.</summary>
public partial class DemoMap : Node
{
    private CheckBox CombatToggle = null;

    [Export] public Texture2D MouseCursor = null;

    [Export] public Faction PlayerFaction = null;

    public void OnTurnBegan(int turn, Faction faction)
    {
        GetNode<HighlightedRegion>("LevelManager/Grid/PlayerAllyTraversable").Visible = faction == PlayerFaction;
        GetNode<HighlightedRegion>("LevelManager/Grid/PlayerLocalDangerZone").Visible = faction == PlayerFaction;
        GetNode<HighlightedRegion>("LevelManager/Grid/PlayerGlobalDangerZone").Visible = faction == PlayerFaction;

        Label label = GetNode<Label>("CanvasLayer/HUD/Status/TurnLabel");
        label.AddThemeColorOverride("font_color", faction.Color);
        label.Text = $"Turn {turn}: {faction.Name}";
    }

    public void OnEnabledInputActionsUpdated(StringName[] actions)
    {
        foreach (ControlHint hint in GetNode("CanvasLayer/HUD/Hints").GetChildren().OfType<ControlHint>())
            hint.Visible = actions.Contains(hint.Get(ControlHint.PropertyName.Action).AsStringName());
        GetNode<CanvasItem>("CanvasLayer/HUD/Hints/CursorHint").Visible = actions.Intersect([
            InputManager.DigitalMoveUp, InputManager.DigitalMoveLeft, InputManager.DigitalMoveDown, InputManager.DigitalMoveRight,
            InputManager.AnalogMoveUp,  InputManager.AnalogMoveLeft,  InputManager.AnalogMoveDown,  InputManager.AnalogMoveRight
        ]).Any();
    }

    public void OnCombatSceneToggled(bool enable) => GetNode<LevelManager>("LevelManager").PlayCombatOnMap = !enable;

    public void OnPause() => CombatToggle.Visible = true;

    public void OnResume() => CombatToggle.Visible = false;

    public void OnPlayerLocalDangerZoneUpdated(Godot.Collections.Dictionary<UnitAction, Godot.Collections.Array<Vector2I>> cells)
    {
        GetNode<HighlightedRegion>("LevelManager/Grid/PlayerLocalDangerZone").SetUsedCells(cells.Values.SelectMany((c) => c).ToHashSet());
    }

    public void OnPlayerGlobalDangerZoneUpdated(Godot.Collections.Dictionary<UnitAction, Godot.Collections.Array<Vector2I>> cells)
    {
        GetNode<HighlightedRegion>("LevelManager/Grid/PlayerGlobalDangerZone").SetUsedCells(cells.Values.SelectMany((c) => c).ToHashSet());
    }

    public override void _EnterTree()
    {
        base._EnterTree();
        if (!Engine.IsEditorHint())
            LevelEvents.TurnBegan += OnTurnBegan;
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        if (!Engine.IsEditorHint())
            LevelEvents.TurnBegan -= OnTurnBegan;
    }

    public override void _Ready()
    {
        base._Ready();
        if (!Engine.IsEditorHint())
        {
            Input.SetCustomMouseCursor(MouseCursor);
            OnCombatSceneToggled((CombatToggle = GetNode<CheckBox>("CanvasLayer/PauseOverlay/CombatToggle")).ButtonPressed);
        }
    }
}