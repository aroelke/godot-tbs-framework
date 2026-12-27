using Godot;
using System;
using TbsFramework.Nodes.Components;
using TbsFramework.Scenes.Level.Control;
using TbsFramework.Nodes;
using TbsFramework.Scenes.Data;
using TbsFramework.Scenes.Level;
using TbsFramework.Scenes.Level.Control.Evaluation;
using System.Collections.Generic;
using TbsFramework.Extensions;
using System.Linq;

namespace TbsFramework.Scenes.Rendering;

/// <summary>
/// A unit that moves around the map.  Mostly is just a visual representation of what's where and an interface for the player to
/// interact.
/// </summary>
[GlobalClass, Tool]
public partial class Unit : GridNode
{
    public const string NameCollisionWarning = "Another unit has the same name as this one. Make sure units with specified names have unique names.";

    /// <summary>Signal that the unit is done moving along its path.</summary>
    [Signal] public delegate void DoneMovingEventHandler();

    public static StringName GetName(Unit unit)
    {
        if (unit.PersistentStatus is not null && unit.PersistentStatus.Name is not null && unit.PersistentStatus.Name != "")
            return unit.PersistentStatus.Name;
        else if (unit.GetParentOrNull<Army>() is not null)
            return $"{unit.GetParentOrNull<Army>().Name}/{unit.Name}";
        else
            return new(unit.GetPath());
    }

    private readonly NodeCache _cache = null;
    private Army _army = null;
    private AbstractStats _stats = null;
    private Vector2I _target = GridData.InvalidCell;

    private Sprite2D             EditorSprite   => _cache.GetNode<Sprite2D>("EditorSprite");
    private FastForwardComponent Accelerate     => _cache.GetNode<FastForwardComponent>("Accelerate");
    private Path2D               Path           => _cache.GetNode<Path2D>("Path");
    private PathFollow2D         PathFollow     => _cache.GetNode<PathFollow2D>("Path/Follow");

    private void UpdateVisuals(Class @class, Faction faction)
    {
        if (Engine.IsEditorHint())
        {
            if (faction is not null && @class.EditorSprites.TryGetValue(faction, out Texture2D texture))
                EditorSprite.Texture = texture;
            else
            {
                EditorSprite.Texture = @class.DefaultEditorSprite;
                EditorSprite.Modulate = faction?.Color ?? Colors.White;
            }
        }
        else
        {
            Animations?.QueueFree();
            Animations = @class.InstantiateMapAnimations(faction);
            Animations.Grid = Grid;
            GetNode<PathFollow2D>("Path/Follow").AddChild(Animations);

            Animations.UpdateStatus(UnitData.PersistentStatus, UnitData.TransientStatus);
        }
    }

    /// <summary>
    /// If this unit is moved to the end of its movement path while moving, it assumes it was meant to skip the rest of its movement
    /// animation and stops moving.
    /// </summary>
    private void OnMoveSkipped(Vector2I from, Vector2I to)
    {
        if (IsMoving && to == _target)
            PathFollow.ProgressRatio = 1;
    }

    private void OnAvailabilityUpdated(bool active)
    {
        if (active)
            Refresh();
        else
            Finish();
    }

    private void OnFactionUpdated(Faction _, Faction faction)
    {
        if (UnitData.Class is not null)
            UpdateVisuals(UnitData.Class, faction);
    }

    private void OnClassUpdated(Class _, Class @class)
    {
        if (@class is not null)
            UpdateVisuals(@class, UnitData.Faction);
    }

    private void OnStatusUpdated() => Animations?.UpdateStatus(UnitData.PersistentStatus, UnitData.TransientStatus);

    public UnitData UnitData { get; init; } = new();
    public override GridObjectData Data => UnitData;

    /// <summary>
    /// Resource representing the identity of this unit. Don't assign this a value in the editor unless it needs to be carried over from another scene
    /// and/or it needs to be assigned to another object property so that object can refer to this unit.
    /// </summary>
    [Export] public UnitIdentity Identity = null;

    /// <summary>Class this unit belongs to, defining some of its stats and animations.</summary>
    [Export] public Class Class
    {
        get => UnitData.Class;
        set => UnitData.Class = value;
    }

    /// <summary>Persistent part of this unit's status which is shared among all copies of this unit's data created whent it's cloned.</summary>
    [Export] public PersistentUnitStatus PersistentStatus = null;

    /// <summary>
    /// Transient part of this unit's status which is duplicated whenever it'd data is cloned. When the scene starts, the reference here will be
    /// cloned to make sure it's unique.
    /// </summary>
    [Export] public TransientUnitStatus TransientStatus = null;

    /// <summary>Special terrain modifiers to apply to this unit.</summary>
    [Export] public Godot.Collections.Dictionary<Terrain, int> UniqueTerrainModifiers = [];

    /// <summary>Special move distance modifier to apply to this unit.</summary>
    [Export] public int Move = -1;

    /// <summary>Behavior to use for making unit-specific choices during CPU action evaluation.</summary>
    [Export] public Behavior Behavior = null;

    [ExportGroup("Path Traversal", "Move")]

    /// <summary>Base speed, in world pixels/second, to move along the path while moving.</summary>
    [Export] public double MoveSpeed = 320;

    /// <summary>Factor to multiply <see cref="MoveSpeed"/> by while <see cref="MoveAccelerateAction"/> is held down.</summary>
    [Export] public double MoveAccelerationFactor = 2;

    /// <summary>Army to which this unit belongs, which determines its alliances and gives access to its compatriots.</summary>
    public Army Army
    {
        get => _army;
        set
        {
            if (_army != value)
            {
                _army = value;
                UnitData.Faction = _army.Faction;
            }
        }
    }

    /// <summary>Whether or not the unit is currently moving along a path.</summary>
    public bool IsMoving => IsProcessing();

    /// <summary>Box defining the unit's current position and size, in pixels on the battlefield, including during movement.</summary>
    public BoundedNode2D MotionBox => _cache.GetNode<BoundedNode2D>("Path/Follow/MotionBox");

    public UnitMapAnimations Animations { get; private set; } = null;

    public Unit() : base() { _cache = new(this); }

    /// <summary>Put the unit in the "selected" state.</summary>
    public void Select() => Animations.PlaySelected();

    /// <summary>Put the unit in the "idle" state.</summary>
    public void Deselect() => Animations.PlayIdle();

    /// <summary>Put the unit in its "done" state, indicating it isn't available to act anymore.</summary>
    public void Finish()
    {
        Animations.Modulate = Colors.White;
        Animations.PlayDone();
    }

    /// <summary>Restore the unit into its "idle" state from being inactive, indicating that it's ready to act again.</summary>
    public void Refresh()
    {
        if (UnitData.Faction is null || !UnitData.Class.MapAnimationsPaths.ContainsKey(UnitData.Faction))
            Animations.Modulate = UnitData.Faction?.Color ?? Colors.White;
        Animations.PlayIdle();
    }

    /// <summary>Remove the unit from the map and delete its renderer.</summary>
    public void Die()
    {
        if (UnitData.Grid is not null)
            GD.PushWarning($"Dying UnitData backing {Name} still thinks it's on the grid.");

        UnitData.AvailabilityUpdated      -= OnAvailabilityUpdated;
        UnitData.FactionUpdated           -= OnFactionUpdated;
        UnitData.ClassUpdated             -= OnClassUpdated;
        UnitData.PersistentStatus.Changed -= OnStatusUpdated;
        UnitData.TransientStatus.Changed  -= OnStatusUpdated;
        UnitData.Renderer = null;

        QueueFree();
    }

    /// <summary>Move the unit along a path of <see cref="Grid"/> cells.</summary>
    /// <param name="path">Coordinates of the cells to move along.</param>
    public void MoveAlong(Path path)
    {
        if (path[0] != Data.Cell)
            throw new ArgumentException("The first cell in the path must be the unit's cell");

        // Assumes the path doesn't start and end on the unit's current cell, which shouldn't happen anyway
        Data.WhenDoneMoving(path[^1], () => EmitSignal(SignalName.DoneMoving));
        if (path.Count > 1)
        {
            _target = path[^1];
            foreach (Vector2I cell in path)
                Path.Curve.AddPoint(Grid.PositionOf(cell) - Position);
            Data.CellChanged += OnMoveSkipped;
            SetProcess(true);
        }
    }

    public override void _Ready()
    {
        base._Ready();

        if (Engine.IsEditorHint())
        {
            // In editor, for convenience, it is allowed to have multiple units assigned the same status resources
            UnitData.PersistentStatus = PersistentStatus;
            UnitData.TransientStatus = TransientStatus;
        }
        else
        {
            // ... but in-game, status resources need to be unique per unit so updates to one don't get reflected in another
            UnitData.PersistentStatus = (PersistentUnitStatus)PersistentStatus.Clone();
            UnitData.TransientStatus = (TransientUnitStatus)TransientStatus.Clone();

            if (UnitData.PersistentStatus.Name is null || UnitData.PersistentStatus.Name == "")
                UnitData.PersistentStatus.Name = GetName(this);
            UnitData.TransientStatus.Initialize(UnitData.PersistentStatus);
        }

        if (UnitData.Class is not null)
            UpdateVisuals(UnitData.Class, UnitData.Faction);
        if (!Engine.IsEditorHint())
        {
            UnitData.Behavior = Behavior;
            UnitData.Renderer = this;
            UnitData.Identity = Identity ??= new();

            RemoveChild(EditorSprite);
            EditorSprite.QueueFree();
            Animations.PlayIdle();

            Path.Curve = new();
            MotionBox.Size = Size;
            SetProcess(false);

            UnitData.TerrainCosts = new(UniqueTerrainModifiers);
            UnitData.Move = Move;

            UnitData.AvailabilityUpdated      += OnAvailabilityUpdated;
            UnitData.FactionUpdated           += OnFactionUpdated;
            UnitData.ClassUpdated             += OnClassUpdated;
            UnitData.PersistentStatus.Changed += OnStatusUpdated;
            UnitData.TransientStatus.Changed  += OnStatusUpdated;
        }
    }

    public override string[] _GetConfigurationWarnings()
    {
        List<string> warnings = [.. base._GetConfigurationWarnings() ?? []];

        if (PersistentStatus is not null && PersistentStatus.Name is not null && PersistentStatus.Name != "")
        {
            IEnumerable<Unit> units = ((SceneTree)Engine.GetMainLoop()).Root.GetDescendants().OfType<Unit>();
            if (units.Any((u) => !ReferenceEquals(u, this) && u?.PersistentStatus.Name == PersistentStatus.Name))
                warnings.Add(NameCollisionWarning);
        }

        return [..warnings];
    }

    public override void _Process(double delta)
    {
        base._Process(delta);

        if (Engine.IsEditorHint())
        {
            if (UnitData.Class is not null && EditorSprite.Texture is null)
                UpdateVisuals(UnitData.Class, UnitData.Faction);
        }
        else
        {
            Vector2 prev = PathFollow.Position;
            PathFollow.Progress += (float)(MoveSpeed*(Accelerate.Active ? MoveAccelerationFactor : 1)*delta);
            Vector2 change = PathFollow.Position - prev;
            if (change != Vector2.Zero)
                Animations.PlayMove(change);

            if (PathFollow.ProgressRatio >= 1)
            {
                Data.CellChanged -= OnMoveSkipped;
                Animations.PlaySelected();
                PathFollow.Progress = 0;
                Path.Curve.ClearPoints();
                SetProcess(false);
                Data.Cell = _target;
                _target = GridData.InvalidCell;
            }
        }
    }
}