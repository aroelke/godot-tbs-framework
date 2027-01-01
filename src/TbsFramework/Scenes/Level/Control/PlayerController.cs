using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using TbsFramework.Extensions;
using TbsFramework.Nodes;
using TbsFramework.Nodes.Components;
using TbsFramework.Nodes.StateCharts;
using TbsFramework.Scenes.Data;
using TbsFramework.Scenes.Level.Events;
using TbsFramework.Scenes.Rendering;
using TbsFramework.UI;
using TbsFramework.UI.Controls.Device;

using static TbsFramework.Extensions.GodotObjectExtensions;

using ActionZones = Godot.Collections.Dictionary<TbsFramework.Scenes.Level.Control.UnitAction, Godot.Collections.Array<Godot.Vector2I>>;
using CellList = Godot.Collections.Array<Godot.Vector2I>;

namespace TbsFramework.Scenes.Level.Control;

/// <summary>Controls units based on player input.  Also includes UI elements to facilitate gameplay.</summary>
[Icon("uid://csdm8hrgterwn"), Tool]
public partial class PlayerController : ArmyController
{
    /// <summary>Signals that the cells used for display a selected unit's movement and/or action ranges have been updated.</summary>
    /// <param name="traversable">Cells the selected unit can move on.</param>
    /// <param name="ranges">
    /// Mapping of actions the selected unit can perform onto the cells it can perform them on. If an action range should be cleared, it
    /// may not be present in the map (as opposed to mapping it to an empty list of cells).
    /// </param>
    [Signal] public delegate void ActionRangesUpdatedEventHandler(CellList traversable, ActionZones ranges);

    /// <summary>Signals that a unit's movement path has been updated, e.g. to draw it on the map.</summary>
    /// <param name="cells">List of cells, in order, to draw. Can be empty to signify clearing an existing path.</param>
    [Signal] public delegate void PathUpdatedEventHandler(CellList cells);

    /// <summary>Signals an update to the set of cells indicating where a tracked allied unit can move.</summary>
    [Signal] public delegate void AllyTraversableZoneUpdatedEventHandler(CellList cells);

    /// <summary>
    /// Signals an update to the set of cells indicating where a tracked enemy unit can perform the actions
    /// in <see cref="ZoneLocalDangerActions"/>.
    /// </summary>
    [Signal] public delegate void LocalDangerZoneUpdatedEventHandler(ActionZones cells);

    /// <summary>
    /// Signals an update to the cells indicating where an enemy unit can perform the actions in
    /// <see cref="ZoneLocalDangerActions"/>.
    /// </summary>
    [Signal] public delegate void GlobalDangerZoneUpdatedEventHandler(ActionZones cells);

    private static readonly StringName PathTileSetProperty = "PathTileSet";
    private static readonly StringName PathTerrainSetProperty = "PathTerrainSet";

    private static readonly StringName SelectEvent  = "select";
    private static readonly StringName PathEvent    = "path";
    private static readonly StringName CommandEvent = "command";
    private static readonly StringName TargetEvent  = "target";
    private static readonly StringName FinishEvent  = "finish";
    private static readonly StringName CancelEvent  = "cancel";
    private static readonly StringName WaitEvent    = "wait";

    private readonly NodeCache _cache = null;
    private Grid _grid = null;
    private UnitAction[] _actions = null;

    private UnitData _selected = null, _target = null;
    private Path _path = null;

    private StateChart        State               => _cache.GetNode<StateChart>("State");
    private Cursor            Cursor              => _cache.GetNodeOrNull<Cursor>("Cursor");
    private Sprite2D          CursorSprite        => _cache.GetNodeOrNull<Sprite2D>("Cursor/Sprite");
    private Pointer           Pointer             => _cache.GetNode<Pointer>("Pointer");
    private TextureRect       PointerSprite       => _cache.GetNodeOrNull<TextureRect>("Pointer/Canvas/Mouse");
    private CanvasLayer       UserInterface       => _cache.GetNode<CanvasLayer>("UserInterface");
    private AudioStreamPlayer SelectSoundPlayer   => _cache.GetNodeOrNull<AudioStreamPlayer>("SoundLibrary/SelectSound");
    private AudioStreamPlayer CancelSoundPlayer   => _cache.GetNodeOrNull<AudioStreamPlayer>("SoundLibrary/CancelSound");
    private AudioStreamPlayer ErrorSoundPlayer    => _cache.GetNodeOrNull<AudioStreamPlayer>("SoundLibrary/ErrorSound");
    private AudioStreamPlayer ZoneOnSoundPlayer   => _cache.GetNodeOrNull<AudioStreamPlayer>("SoundLibrary/ZoneOnSound");
    private AudioStreamPlayer ZoneOffSoundPlayer  => _cache.GetNodeOrNull<AudioStreamPlayer>("SoundLibrary/ZoneOffSound");

    public override Grid Grid
    {
        get => _grid;
        set
        {
            if (_grid != value)
            {
                _grid = value;
                if (Cursor is not null)
                    Cursor.Grid = _grid;
                if (Pointer is not null)
                    Pointer.World = _grid;
            }
        }
    }

    /// <summary>Source ID of the tiles withing <see cref="_pathTiles"/> to use for drawing the path a unit will move along.</summary>
    public int PathTilesSourceId = -1;

    /// <summary>ID of the terrain within <see cref="PathTerrainSet"/> to use for connecting the arrow of the path a unit will move along.</summary>
    public int PathTerrain = -1;

    public PlayerController() : base() { _cache = new(this); }
#region Exports
    /// <summary>Sprite to use for the grid cursor.</summary>
    [Export, ExportGroup("Control Interface/Input")] public Texture2D CursorSpriteTexture
    {
        get => CursorSprite?.Texture;
        set
        {
            if (CursorSprite is not null)
                CursorSprite.Texture = value;
        }
    }

    /// <summary>Offset of the sprite from the origin of the texture to use for positioning it within a cell.</summary>
    [Export(PropertyHint.None, "suffix:px"), ExportGroup("Control Interface/Input")] public Vector2 CursorSpriteOffset
    {
        get => CursorSprite?.Offset ?? Vector2.Zero;
        set
        {
            if (CursorSprite is not null)
                CursorSprite.Offset = value;
        }
    }

    /// <summary>Sprite to use for the analog (not mouse) pointer.</summary>
    [Export, ExportGroup("Control Interface/Input")] public Texture2D PointerSpriteTexture
    {
        get => PointerSprite?.Texture;
        set
        {
            if (PointerSprite is not null)
                PointerSprite.Texture = value;
        }
    }

    /// <summary>Offset of the analog pointer sprite from the origin of the texture.</summary>
    [Export(PropertyHint.None, "suffix:px"), ExportGroup("Control Interface/Input")] public Vector2 PointerSpriteOffset
    {
        get => PointerSprite?.Position ?? Vector2.Zero;
        set
        {
            if (PointerSprite is not null)
                PointerSprite.Position = value;
        }
    }

    /// <summary>
    /// Mapping of direction vectors onto the tile set atlas coordinates to use for their arrowheads in cases where path arrows have different
    /// starts and ends. Leave empty if that's not the case.
    /// </summary>
    [Export, ExportGroup("Control Interface/Path")] public Godot.Collections.Dictionary<Vector2, Vector2I> PathArrowheadCoordinates = [];

    /// <summary>Color to modulate the action ranges with while hovering over a unit.</summary>
    [Export] public Color ActionRangeHoverModulate = Colors.White with { A = 0.66f };

    /// <summary>Color to modulate the action ranges with while a unit is selected.</summary>
    [Export] public Color ActionRangeSelectModulate = Colors.White;

    /// <summary>Actions enemies can perform that determine what ranges to show when danger zones are shown.</summary>
    [Export] public UnitAction[] ZoneLocalDangerActions = [];

    /// <summary>Sound to play when the cursor moves to a new cell.</summary>
    [Export, ExportGroup("Sounds")] public AudioStream CursorMoveSound
    {
        get => Cursor?.MoveSound;
        set
        {
            if (Cursor is not null)
                Cursor.MoveSound = value;
        }
    }

    /// <summary>Sound to play when making a selection.</summary>
    [Export, ExportGroup("Sounds")] public AudioStream SelectSound
    {
        get => SelectSoundPlayer?.Stream;
        set
        {
            if (SelectSoundPlayer is not null)
                SelectSoundPlayer.Stream = value;
        }
    }

    /// <summary>Sound to play when cancelling a selection.</summary>
    [Export, ExportGroup("Sounds")] public AudioStream CancelSound
    {
        get => CancelSoundPlayer?.Stream;
        set
        {
            if (CancelSoundPlayer is not null)
                CancelSoundPlayer.Stream = value;
        }
    }

    /// <summary>Sound to play when an invalid selection is made.</summary>
    [Export, ExportGroup("Sounds")] public AudioStream ErrorSound
    {
        get => ErrorSoundPlayer?.Stream;
        set
        {
            if (ErrorSoundPlayer is not null)
                ErrorSoundPlayer.Stream = value;
        }
    }

    /// <summary>Sound to play when turning on a danger or movement zone.</summary>
    [Export, ExportGroup("Sounds")] public AudioStream ZoneOnSound
    {
        get => ZoneOnSoundPlayer?.Stream;
        set
        {
            if (ZoneOnSoundPlayer is not null)
                ZoneOnSoundPlayer.Stream = value;
        }
    }

    /// <summary>Sound to play when turning off a danger or movement zone.</summary>
    [Export, ExportGroup("Sounds")] public AudioStream ZoneOffSound
    {
        get => ZoneOffSoundPlayer?.Stream;
        set
        {
            if (ZoneOffSoundPlayer is not null)
                ZoneOffSoundPlayer.Stream = value;
        }
    }
#endregion
#region Danger Zone
    private readonly HashSet<UnitData> _tracked = [];
    private bool _showGlobalDangerZone = false;

    private void UpdateDangerZones()
    {
        // Untrack any units that have been removed from the grid since last update
        foreach (UnitData unit in _tracked)
            if (unit.Grid is null)
                _tracked.Remove(unit);

        IEnumerable<UnitData> allies = _tracked.Where((u) => Faction.AlliedTo(u.Faction));
        IEnumerable<UnitData> enemies = _tracked.Where((u) => !Faction.AlliedTo(u.Faction));

        EmitSignalAllyTraversableZoneUpdated([.. allies.SelectMany(static (u) => u.GetTraversableCells())]);
        EmitSignalLocalDangerZoneUpdated(new(ZoneLocalDangerActions.ToDictionary((a) => a, (a) => new CellList(enemies.SelectMany(a.GetAllTargetCells)))));
        if (_showGlobalDangerZone)
            EmitSignalGlobalDangerZoneUpdated(new(ZoneLocalDangerActions.ToDictionary((a) => a, (a) => new CellList(Grid.Data.Occupants.Values.Where((u) => !Faction.AlliedTo(u)).SelectMany(a.GetAllTargetCells)))));
        else
            EmitSignalGlobalDangerZoneUpdated([]);
    }

    /// <returns>The audio player that plays the "zone on" or "zone off" sound depending on <paramref name="on"/>.</returns>
    private AudioStreamPlayer ZoneUpdateSound(bool on) => on ? ZoneOnSoundPlayer : ZoneOffSoundPlayer;
#endregion
#region Initialization and Finalization
    public override void InitializeTurn()
    {
        UpdateDangerZones();

        IEnumerable<UnitData> units = Faction.GetUnits(Grid.Data);
        Cursor.Data.Cell = units.Any() ? units.First().Cell : Vector2I.Zero;

        Cursor.Resume();
        Pointer.StopWaiting();
    }

    public override void FinalizeAction()
    {
        UpdateDangerZones();
        IEnumerable<UnitData> units = Faction.GetUnits(Grid.Data);
        EmitSignalProgressUpdated(
            units.Count(static (u) => !u.Active) + 1, // Add one to account for the unit that just finished
            units.Count(static (u) => u.Active) - 1
        );
        EmitSignalEnabledInputActionsUpdated([]);
    }

    public override void FinalizeTurn()
    {
        base.FinalizeTurn();
        Cursor.Halt(hide:true);
        Pointer.StartWaiting(hide:true);
    }
#endregion
#region State Independent
    private void OnCameraBoundsUpdated(Rect2I bounds) => Pointer.Bounds = bounds;

    private void ShowMenu(Vector2I cell, IEnumerable<NamedAction> options, Action canceled, Action @finally=null)
    {
        Cursor.Halt(hide:true);
        Pointer.StartWaiting(hide:false);
        LevelEvents.FocusCamera(null);
        LevelEvents.ShowMenu(cell, options, canceled, () => {
            if (@finally is not null)
                @finally();
            LevelEvents.RevertCameraFocus();
        });
    }

    public void OnCancel() => CancelSoundPlayer.Play();
    public void OnFinish() => SelectSoundPlayer.Play();

    public void OnPointerFlightStarted(Vector2 target)
    {
        State.SendEvent(WaitEvent);
        LevelEvents.FocusCamera(Pointer);
    }

    public void OnPointerFlightCompleted()
    {
        State.SendEvent(FinishEvent);
        LevelEvents.RevertCameraFocus();
    }

    public override void FastForwardTurn() => throw new NotImplementedException("Fast forward doesn't make sense for the player controller yet");
#endregion
#region Ready
    public void OnReadyInput(InputEvent @event)
    {
        // Force the unit to warp to the end of its path, which causes it to immediately stop moving
        if (@event.IsActionPressed(InputManager.Cancel) && (_selected?.Renderer.IsMoving ?? false))
            _selected.Cell = _path[^1];
    }
#endregion
#region Active
    public void OnActiveInput(InputEvent @event)
    {
        if (@event.IsActionPressed(InputManager.Cancel))
        {
            State.SendEvent(CancelEvent);
            EmitSignalSelectionCanceled();
        }

        if (@event.IsActionPressed(InputManager.ToggleDangerZone))
        {
            if (Cursor.Grid.Data.Occupants.TryGetValue(Cursor.Data.Cell, out UnitData unit))
            {
                if (!_tracked.Remove(unit))
                    _tracked.Add(unit);
                ZoneUpdateSound(_tracked.Contains(unit)).Play();
            }
            else
                ZoneUpdateSound(_showGlobalDangerZone = !_showGlobalDangerZone).Play();
            UpdateDangerZones();
        }
    }
#endregion
#region Unit Selection
    public override void SelectUnit(UnitAction[] actions)
    {
        _actions = actions;

        Cursor.Resume();
        Pointer.StopWaiting();

        if (Grid.Data.Contains(Grid.CellOf(Pointer.Position)))
            Cursor.Data.Cell = Grid.CellOf(Pointer.Position);
        OnSelectCursorCellEntered(Cursor.Data.Cell);
        Callable.From(() => State.SendEvent(SelectEvent)).CallDeferred();
    }

    private void ConfirmCursorSelection(Vector2I cell)
    {
        if (!Cursor.Grid.Data.Occupants.TryGetValue(cell, out UnitData unit) || !unit.Active)
        {
            // Note that units are always active on other armies' turns
            void Cancel()
            {
                CancelSoundPlayer.Play();
                Cursor.Resume();
                Pointer.StopWaiting();
            }

            SelectSoundPlayer.Play();
            EmitSignalEnabledInputActionsUpdated([
                InputManager.DigitalMoveUp, InputManager.DigitalMoveDown,
                InputManager.AnalogMoveUp, InputManager.AnalogMoveDown,
                InputManager.UiHome, InputManager.UiHome,
                InputManager.Select, InputManager.UiAccept, InputManager.Cancel
            ]);
            ShowMenu(
                cell,
                [
                    new(_showGlobalDangerZone ? "Hide Danger Zone" : "Show Danger Zone", () => {
                        ZoneUpdateSound(_showGlobalDangerZone = !_showGlobalDangerZone).Play();
                        UpdateDangerZones();
                        Cursor.Resume();
                        Pointer.StopWaiting();
                    }),
                    new("End Turn", () => {
                        // Cursor is already halted, but the pointer needs to be made invisible
                        Pointer.StartWaiting(hide:true);

                        foreach (UnitData unit in Faction.GetUnits(Grid.Data))
                            unit.Active = false;
                        State.SendEvent(FinishEvent);
                        EmitSignalTurnFastForward();
                        SelectSoundPlayer.Play();
                    })
                ],
                Cancel,
                @finally:() => EmitSignalEnabledInputActionsUpdated([
                    InputManager.DigitalMoveUp, InputManager.DigitalMoveLeft, InputManager.DigitalMoveRight, InputManager.DigitalMoveDown,
                    InputManager.AnalogMoveUp, InputManager.AnalogMoveLeft, InputManager.AnalogMoveRight, InputManager.AnalogMoveDown,
                    InputManager.Previous, InputManager.Next,
                    InputManager.Select,
                    InputManager.ToggleDangerZone
                ])
            );
        }
        else
        {
            if (unit.Faction == Faction)
            {
                State.SendEvent(FinishEvent);
                EmitSignalUnitSelected(unit.Cell);
            }
            else
            {
                if (!_tracked.Remove(unit))
                    _tracked.Add(unit);
                ZoneUpdateSound(_tracked.Contains(unit)).Play();
                UpdateDangerZones();
            }
        }
    }

    public void OnSelectEntered()
    {
        Cursor.CellSelected += ConfirmCursorSelection;

        EmitSignalEnabledInputActionsUpdated([
            InputManager.DigitalMoveUp, InputManager.DigitalMoveLeft, InputManager.DigitalMoveRight, InputManager.DigitalMoveDown,
            InputManager.AnalogMoveUp, InputManager.AnalogMoveLeft, InputManager.AnalogMoveRight, InputManager.AnalogMoveDown,
            InputManager.Previous, InputManager.Next,
            InputManager.Select,
            InputManager.ToggleDangerZone
        ]);
    }

    public void OnSelectInput(InputEvent @event)
    {
        if (@event.IsActionPressed(InputManager.Previous) || @event.IsActionPressed(InputManager.Next))
        {
            if (Cursor.Grid.Data.Occupants.TryGetValue(Cursor.Data.Cell, out UnitData hovered))
            {
                if (@event.IsActionPressed(InputManager.Previous) && hovered.Faction.GetUnitBefore(hovered) is UnitData prev)
                    Cursor.Data.Cell = prev.Cell;
                if (@event.IsActionPressed(InputManager.Next) && hovered.Faction.GetUnitAfter(hovered) is UnitData next)
                    Cursor.Data.Cell = next.Cell;
            }
            else
            {
                IEnumerable<UnitData> units = Faction.GetUnits(Grid.Data);
                IEnumerable<UnitData> active = units.Where(static (u) => u.Active);
                if (active.Any())
                    units = active;
                if (units.Any())
                    Cursor.Data.Cell = units.OrderBy((u) => u.Cell.DistanceTo(Cursor.Data.Cell)).First().Cell;
            }
        }

        if (@event.IsActionPressed(InputManager.Cancel) && Cursor.Grid.Data.Occupants.TryGetValue(Cursor.Data.Cell, out UnitData untrack))
        {
            if (_tracked.Remove(untrack))
            {
                ZoneUpdateSound(false).Play();
                UpdateDangerZones();
            }
        }
    }

    public void OnSelectCursorCellChanged(Vector2I cell) => EmitSignalActionRangesUpdated([], []);

    public void OnSelectCursorCellEntered(Vector2I cell)
    {
        if (Grid.Data.Occupants.TryGetValue(cell, out UnitData unit))
            EmitSignalActionRangesUpdated([..unit.GetTraversableCells()], new(_actions.ToDictionary((a) => a, (a) => new CellList(a.GetAllTargetCells(unit)))));
        else
            EmitSignalActionRangesUpdated([], []);
    }

    public void OnSelectedPointerStopped(Vector2 position) => OnSelectCursorCellEntered(Grid.CellOf(position));

    public void OnSelectExited()
    {
        Cursor.CellSelected -= ConfirmCursorSelection;
        _actions = null;
    }
#endregion
#region Path Selection
    private IEnumerable<Vector2I> _traversable = null;
    private IEnumerable<Vector2I>[] _ranges = null; // parallel to _actions
    private UnitAction _command = null;

    public override void MoveUnit(UnitData unit, UnitAction[] actions)
    {
        Cursor.Resume();
        Pointer.StopWaiting();
        State.SendEvent(PathEvent);

        void InitializePathSelection()
        {
            _target = null;
            _selected = unit;
            _traversable = unit.GetTraversableCells();

            _actions = actions;
            _ranges = [.. _actions.Select((a) => a.GetValidTargetCells(_selected))];
            EmitSignalActionRangesUpdated([.._traversable], new(_actions.ToDictionary((a) => a, (a) => new CellList(a.GetAllTargetCells(unit)))));
            Cursor.SoftRestriction = [.._traversable];
            UpdatePath(Path.Empty(_traversable, _selected.CellCost).Add(unit.Cell));
        }
        if (Grid.CellOf(Pointer.Position) != unit.Cell)
        {
            Pointer.Connect(Pointer.SignalName.PointerMoved, Callable.From<Vector2>(_ => InitializePathSelection()), (uint)ConnectFlags.OneShot);
            if (Cursor.Data.Cell == unit.Cell)
                Cursor.OnCellChanged(Grid.CellOf(Pointer.Position), Cursor.Data.Cell);
            else
                Cursor.Data.Cell = unit.Cell;
        }
        else
        {
            InitializePathSelection();
            Cursor.Data.Cell = unit.Cell;
        }
    }

    private void UpdatePath(Path path)
    {
        _path = path;
        EmitSignalPathUpdated([.._path]);
    }

    private void AddToPath(Vector2I cell)
    {
        // If the previous cell was an ally that could be supported and moved through, add it to the path as if it
        // had been added in the previous movement
        if (_target is not null && _target.Faction.AlliedTo(_selected.Faction) && _traversable.Contains(_target.Cell) && _ranges.Any((r) => r.Contains(_target.Cell)))
            UpdatePath(_path.Add(_target.Cell));

        _target = null;
        _command = null;

        IEnumerable<Vector2I> sources = [];
        if (Cursor.Grid.Data.Occupants.TryGetValue(cell, out UnitData target))
        {
            foreach ((UnitAction action, IEnumerable<Vector2I> range) in _actions.Zip(_ranges))
            {
                if (target != _selected && range.Contains(cell))
                {
                    // Compute cells the highlighted unit could be targeted from
                    IEnumerable<Vector2I> allSources = action.GetSourceCells(_selected, cell);
                    sources = _traversable.Where(allSources.Contains);
                    if (sources.Any())
                    {
                        _target = target;
                        _command = action;

                        // If the end of the path isn't a cell that could act on the target, find the furthest one that can and add
                        // it to the path
                        if (!sources.Contains(_path[^1]))
                        {
                            UpdatePath(sources.Select((c) => _selected.ClampPath(_path.Add(c))).OrderBy(
                                (p) => new Vector2I(-(int)p[^1].DistanceTo(cell), (int)p[^1].DistanceTo(_path[^1])),
                                static (a, b) => a < b ? -1 : a > b ? 1 : 0
                            ).First());
                        }

                        break;
                    }
                }
            }
        }
        if (!sources.Any() && _traversable.Contains(cell))
            UpdatePath(_selected.ClampPath(_path.Add(cell)));
    }

    private void ConfirmPathSelection(Vector2I cell)
    {
        bool occupied = Cursor.Grid.Data.Occupants.TryGetValue(cell, out UnitData occupant);
        UnitData selected = _selected; // Store _selected because changing states could clear or change it, but it may still be needed after the transition
        if (!_traversable.Contains(cell) && !occupied)
        {
            State.SendEvent(CancelEvent);
            EmitSignalSelectionCanceled();
        }
        else if (!occupied || occupant == selected)
        {
            State.SendEvent(FinishEvent);
            EmitSignalEnabledInputActionsUpdated([InputManager.Skip, InputManager.Accelerate]);
            EmitSignalPathConfirmed(selected.Cell, [.._path]);
        }
        else if (occupied && _ranges.Any((r) => r.Contains(occupant.Cell)))
        {
            State.SendEvent(FinishEvent);
            EmitSignalEnabledInputActionsUpdated([InputManager.Skip, InputManager.Accelerate]);
            EmitSignalUnitCommanded(selected.Cell, _command);
            EmitSignalTargetChosen(selected.Cell, occupant.Cell);
            EmitSignalPathConfirmed(selected.Cell, [.._path]);
        }
        else
            ErrorSoundPlayer.Play();
    }

    private void CleanUpPath()
    {
        Cursor.SoftRestriction.Clear();
        EmitSignalPathUpdated([]);
        EmitSignalActionRangesUpdated([], []);
    }

    public void OnPathEntered()
    {
        Cursor.CellChanged += AddToPath;
        Cursor.CellSelected += ConfirmPathSelection;

        EmitSignalEnabledInputActionsUpdated([
            InputManager.DigitalMoveUp, InputManager.DigitalMoveLeft, InputManager.DigitalMoveRight, InputManager.DigitalMoveDown,
            InputManager.AnalogMoveUp, InputManager.AnalogMoveLeft, InputManager.AnalogMoveRight, InputManager.AnalogMoveDown,
            InputManager.Select, InputManager.Cancel,
            InputManager.ToggleDangerZone
        ]);
    }

    public void OnPathCanceled() => CleanUpPath();

    public void OnPathFinished()
    {
        Cursor.Halt(hide:false);
        Pointer.StartWaiting(hide:false);
        _selected.WhenDoneMoving(_path[^1], UpdateDangerZones);
        CleanUpPath();
    }

    public void OnPathExited()
    {
        Cursor.CellChanged -= AddToPath;
        Cursor.CellSelected -= ConfirmPathSelection;
        _selected = null;
        _traversable = null;
        _actions = null;
        _ranges = null;
    }
#endregion
#region Command Selection
    public override void CommandUnit(UnitData source, UnitAction[] commands, UnitAction cancel)
    {
        EmitSignalActionRangesUpdated([], new(commands.ToDictionary((a) => a, (a) => new CellList(a.GetTargetCells(source, source.Cell)))));

        Callable.From(() => {
            State.SendEvent(CommandEvent);

            List<NamedAction> cmds = [.. commands.Where((c) =>
                c.CanPerform(source, source.Cell) && (!c.RequiresTarget || c.GetTargetCells(source, source.Cell).Any())).Select((c) =>
                    new NamedAction() { Name = c.Name, Action = () => {
                        EmitSignalActionRangesUpdated([], new(){ [c] = [..c.GetTargetCells(source, source.Cell)] });
                        State.SendEvent(FinishEvent);
                        EmitSignalUnitCommanded(source.Cell, c);
                    }})];
            ShowMenu(source.Cell, cmds, () => {
                State.SendEvent(CancelEvent);
                EmitSignalUnitCommanded(source.Cell, cancel);
                UpdateDangerZones();
                OnCancel();
            });
        }).CallDeferred();
    }

    public void OnCommandEntered()
    {
        EmitSignalEnabledInputActionsUpdated([
            InputManager.DigitalMoveUp, InputManager.DigitalMoveDown,
            InputManager.AnalogMoveUp, InputManager.AnalogMoveDown,
            InputManager.UiHome, InputManager.UiHome,
            InputManager.Select, InputManager.UiAccept, InputManager.Cancel
        ]);
    }
#endregion
#region Target Selection
    private IEnumerable<Vector2I> _targets = null;

    public override void SelectTarget(UnitData source, IEnumerable<Vector2I> targets)
    {
        Cursor.Resume();
        Pointer.StopWaiting();
        State.SendEvent(TargetEvent);

        void InitializeTargetSelection() => _selected = source;
        Vector2I next = targets.OrderBy((c) => Cursor.Data.Cell.DistanceTo(c)).First();
        Pointer.AnalogTracking = false;
        Cursor.Wrap = true;
        if (Grid.CellOf(Pointer.Position) != next)
            Pointer.Connect(Pointer.SignalName.PointerMoved, Callable.From<Vector2>(_ => InitializeTargetSelection()), (uint)ConnectFlags.OneShot);
        else
            InitializeTargetSelection();
        Cursor.Data.Cell = next;
        Cursor.HardRestriction = [.. _targets=targets];
    }

    private void ConfirmTargetSelection(Vector2I cell)
    {
        UnitData selected = _selected; // Store _selected because changing states could clear or change it, but it may still be needed after the transition
        if (Cursor.Data.Cell != Grid.CellOf(Pointer.Position))
        {
            State.SendEvent(CancelEvent);
            EmitSignalTargetCanceled(selected.Cell);
        }
        else if (Cursor.Grid.Data.Occupants.TryGetValue(cell, out UnitData target))
        {
            Cursor.Halt(hide:false);
            Pointer.StartWaiting(hide:false);

            State.SendEvent(FinishEvent);
            EmitSignalTargetChosen(selected.Cell, target.Cell);
        }
    }

    public void OnTargetEntered()
    {
        Cursor.CellSelected += ConfirmTargetSelection;

        EmitSignalEnabledInputActionsUpdated([
            InputManager.DigitalMoveUp, InputManager.DigitalMoveLeft, InputManager.DigitalMoveRight, InputManager.DigitalMoveDown,
            InputManager.AnalogMoveUp, InputManager.AnalogMoveLeft, InputManager.AnalogMoveRight, InputManager.AnalogMoveDown,
            InputManager.Previous, InputManager.Next,
            InputManager.Select, InputManager.Cancel,
            InputManager.ToggleDangerZone
        ]);
    }

    public void OnTargetInput(InputEvent @event)
    {
        int next = 0;
        if (@event.IsActionPressed(InputManager.Previous))
            next = -1;
        else if (@event.IsActionPressed(InputManager.Next))
            next = 1;

        if (next != 0)
        {
            if (_targets.Contains(Cursor.Data.Cell))
            {
                if (_targets.Count() > 1)
                {
                    Vector2I[] cells = [.. _targets];
                    Cursor.Data.Cell = cells[(Array.IndexOf(cells, Cursor.Data.Cell) + next + cells.Length) % cells.Length];
                }
            }
            else
                GD.PushError("Cursor is not on an actionable cell during targeting");
        }
    }

    public void OnTargetCompleted()
    {
        EmitSignalActionRangesUpdated([], []);

        Pointer.AnalogTracking = true;
        Cursor.HardRestriction = Cursor.HardRestriction.Clear();
        Cursor.Wrap = false;
    }

    public void OnTargetExited()
    {
        Cursor.CellSelected -= ConfirmTargetSelection;
        _selected = null;
    }
#endregion
#region Engine Events
    public override void _EnterTree()
    {
        base._EnterTree();
        if (!Engine.IsEditorHint())
            LevelEvents.CameraBoundsUpdated += OnCameraBoundsUpdated;
    }

    public override void _Ready()
    {
        base._Ready();
        if (!Engine.IsEditorHint())
        {
            CallDeferred<BoundedNode2D>(LevelEvents.FocusCamera, Pointer);
            Cursor.Halt();
        }
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        if (!Engine.IsEditorHint())
            LevelEvents.CameraBoundsUpdated -= OnCameraBoundsUpdated;
    }
}
#endregion