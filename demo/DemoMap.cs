using System.Collections.Generic;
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
    private HighlightedRegion _move = null, _attack = null, _heal = null;
    private CheckBox _combatToggle = null;

    private void UpdateDangerZone(NodePath path, Godot.Collections.Dictionary<UnitAction, Godot.Collections.Array<Vector2I>> cells)
    {
        Callable.From<Godot.Collections.Array<Vector2I>>(GetNode<HighlightedRegion>(path).SetUsedCells).CallDeferred(new Godot.Collections.Array<Vector2I>(cells.Values.SelectMany((c) => c).ToHashSet()));
    }

    [Export] public Texture2D MouseCursor = null;

    [Export] public Faction PlayerFaction = null;

    [Export] public UnitAction AttackAction = null;

    [Export] public UnitAction HealAction = null;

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

    public void OnPause() => _combatToggle.Visible = true;

    public void OnResume() => _combatToggle.Visible = false;

    public void OnPlayerActionRangesUpdated(Godot.Collections.Array<Vector2I> traversable, Godot.Collections.Dictionary<UnitAction, Godot.Collections.Array<Vector2I>> ranges)
    {
        Callable.From<Godot.Collections.Array<Vector2I>>(_move.SetUsedCells).CallDeferred(traversable);
        Callable.From<Godot.Collections.Array<Vector2I>>(_attack.SetUsedCells).CallDeferred(new Godot.Collections.Array<Vector2I>(ranges.GetValueOrDefault(AttackAction, []).Except(traversable)));
        Callable.From<Godot.Collections.Array<Vector2I>>(_heal.SetUsedCells).CallDeferred(new Godot.Collections.Array<Vector2I>(ranges.GetValueOrDefault(HealAction, []).Except([..traversable, ..ranges.GetValueOrDefault(AttackAction, [])])));
    }

    public void OnPlayerLocalDangerZoneUpdated(Godot.Collections.Dictionary<UnitAction, Godot.Collections.Array<Vector2I>> cells) => UpdateDangerZone("LevelManager/Grid/PlayerLocalDangerZone", cells);
    public void OnPlayerGlobalDangerZoneUpdated(Godot.Collections.Dictionary<UnitAction, Godot.Collections.Array<Vector2I>> cells) => UpdateDangerZone("LevelManager/Grid/PlayerGlobalDangerZone", cells);

    public void OnPlayerPathUpdated(Godot.Collections.Array<Vector2I> cells)
    {
        TileMapLayer path = GetNode<TileMapLayer>("LevelManager/Grid/PlayerPath");
        path.Clear();
        if (cells.Count > 1)
            Callable.From<Godot.Collections.Array<Vector2I>>((c) => path.SetCellsTerrainPath(c, 1, 0)).CallDeferred(cells);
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

        _move = GetNode<HighlightedRegion>("LevelManager/Grid/PlayerMoveRange");
        _attack = GetNode<HighlightedRegion>("LevelManager/Grid/PlayerAttackRange");
        _heal = GetNode<HighlightedRegion>("LevelManager/Grid/PlayerHealRange");

        if (!Engine.IsEditorHint())
        {
            Input.SetCustomMouseCursor(MouseCursor);
            OnCombatSceneToggled((_combatToggle = GetNode<CheckBox>("CanvasLayer/PauseOverlay/CombatToggle")).ButtonPressed);
        }
    }
}