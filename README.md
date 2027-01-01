# C# Turn-Based Strategy Framework for Godot
[![test](https://github.com/aroelke/godot-tbs-framework/actions/workflows/godot-ci.yml/badge.svg)](https://github.com/aroelke/godot-tbs-framework/actions/workflows/godot-ci.yml)
## Introduction
This is a framework written in C# for building turn-based strategy games in Godot 4.5 or later. It has the following features:
 - Support for a variable number of factions with customizable alliances that can be controlled either by player or CPU
 - Fully customizable units with classes and stats specified with resources
 - A flexible system for specifying unit actions using resources
 - Multiple types of CPU behavior that can be specified per unit, including:
   - "Passive" or "guarding" behavior, which prevents movement and optionally also action
   - Aggressive behavior, where CPU units will chase and attack enemies
   - Switching between different behaviors based on time or locations of other units on the map
 - A variety of map objectives that can be combined in multiple ways, including:
   - Defeat specific enemy units or all units in a faction
   - Survive for some number of turns (or complete another objective within some number of turns)
   - Occupy a region of the map with an option to require an action be performed there and/or require multiple units to be there
   - Using any objective as failure rather than success (e.g. all player units being defeated leads to failure)
- Display of combat using a cut scene where participating units attack each other or by playing animations directly on the map
- Free switching between keyboard, mouse, and gamepad controls with free switching between joystick and dpad controls on gamepad
## How to Use the Framework
### Setting Up a Map Scene
A "map scene" is a scene containing the grid and units that move around it. This is where the player will interact with units and
command them, moving them around and controlling their interactions with each other.
#### The Scene Tree
Most nodes in this scene must be arranged in a specific hierarchical manner, which is used to determine units' allegiances to factions
and the turn order, among other things.

The hierarchy looks like this:
- [`LevelManager`](src/TbsFramework/Scenes/Level/Events/LevelManager.tscn)
  - [`CombatController`](src/TbsFramework/Scenes/Level/CombatController.cs) if combat animations should be playable on the map _(optional)_
  - [`Grid`](src/TbsFramework/Scenes/Level/Map/Grid.tscn)
    - "Ground" `TileMapLayer`
    - "Terrain" `TileMapLayer`
    - Any number of additional `TileMapLayer`s or [`HighlightedRegion`](src/TbsFramework/Scenes/Rendering/HighlightedRegion.tscn)s
      representing special regions of the map
  - First [`Army`](src/TbsFramework/Scenes/Level/Object/Group/Army.tscn)
    - `ArmyController` (either [`PlayerController`](src/TbsFramework/Scenes/Level/Control/PlayerController.tscn) or
      [`AIController`](src/TbsFramework/Scenes/Level/Control/AIController.tscn))
    - Any number of [`Unit`](src/TbsFramework/Scenes/Level/Object/Unit.tscn)s
  - Second `Army`, etc.

#### Event Controller
The scene tree should also contain an [`EventController`](src/TbsFramework/Scenes/Level/Events/EventController.tscn), which is intended to
be used for scripting custom map events. Whenever an `Army` begins its turn, a `Unit` ends its action, or an `Army` ends its turn, the
`LevelManager` will signal the event and wait for an acknowledgment signal that returns control to it. The `EventController` receives these
signals and returns control once its scripted event is complete. By default, `EventController` will do nothing with these signals except
check that any objectives have been completed and then returns control to the `LevelManager` if none have been. Subclasses of
`EventController` can override the `_TurnBegan()`, `_ActionEnded()`, and `_TurnEnded()` methods to customize this behavior. The
`EventController` does not have to be in any specific place in the scene tree and could even be the root if desired.

#### Map Objectives
Map objectives are specified using a tree of [`GridCondition`](src/TbsFramework/Scenes/Level/Conditions/GridCondition.cs) resources which
can be assigned to the `Success` or `Failure` properties of the `EventController`. These `GridCondition`s represent flags whose conditions
are satisfied based on the state of the grid. There are several types of `GridCondition`s available:
- [`TurnCondition`](src/TbsFramework/Scenes/Level/Conditions/TurnCondition.cs): Satisfied when the turn counter reaches or exceeds a
  specific value
- [`UnitsRemainingCondition`](src/TbsFramework/Scenes/Level/Conditions/UnitsRemainingCondition.cs): Satisfied when the number of units
  remaining on the grid from a collection passes a specified comparison to a specified value (e.g. there are no player units remaining)
- [`InRangeCondition`](src/TbsFramework/Scenes/Level/Conditions/InRangeCondition.cs): Satisfied when the number of units in one group
  within range of the units in another group passes a comparison to a value (e.g. when any player unit is within range of a specific
  enemy unit)
- [`RegionCondition`](src/TbsFramework/Scenes/Level/Conditions/RegionCondition.cs): Similar to `InRangeCondition`, except the tested
  area is manually specified rather than being based on the position of a group of units (e.g. a player unit is on a castle gate)

`GridCondition`s can be combined by using an
[`AggregateCondition`](src/TbsFramework/Scenes/Level/Conditions/AggregateCondition.cs) or negated using a
[`NegativeCondition`](src/TbsFramework/Scenes/Level/Conditions/NegativeCondition.cs).

`GridCondition` does not store any information about a grid.  Instead, it can be used to test a grid using its `IsSatisfied(GridData)`
method. The result of this can be used for any purpose.  For example, the `EventController` base class uses it to determine if a
success or failure objective has been met and the `ConditionalBehavior` class uses it to select which of two `Behavior`s an AI-controlled
unit will use to determine its available actions.

#### Creating an Army
Each [`Army`](src/TbsFramework/Scenes/Level/Object/Group/Army.tscn) has three main components:
- A [`Faction`](src/TbsFramework/Data/Faction.cs) property which is specified using a `Faction` resource and determines the alliance it has
  with other factions
- One `ArmyController` child node that specifies if the `Army` is [player-controlled](src/TbsFramework/Scenes/Level/Control/PlayerController.tscn)
  or [CPU-controlled](src/TbsFramework/Scenes/Level/Control/AIController.tscn)
- Any number of [`Unit`](src/TbsFramework/Scenes/Level/Object/Unit.tscn) child nodes

Any number of `Army`s can be present on the map, but each one should have a unique `Faction`. If a `Unit` is dragged directly into the scene
tree as a child of an `Army`, the `Army` will automatically set that `Unit`'s `Faction` to its own. By default, the first `Army` in the tree
will be the one to take its first turn, but `LevelManager` has a `StartingArmy` property that allows specification of who takes the first
turn. Subsequent turns follow the order each `Army` in the tree is listed.

#### Units and Stats
A unit's status is separated into three components: it's "transient" status, its "persistent"
status, and its class. The transient status must inherit from [`TransientUnitStatus`](src/TbsFramework/Scenes/Data/TransientUnitStatus.cs)
and specifies the part of a unit's status that could be directly changed by unit actions, such as health or set of conditions. More
technically, each unit's instance of this status can be duplicated whenever a CPU-controlled army simulates an action in order to select
a potential action to perform. The persistent status must inherit from
[`PersistentUnitStatus`](src/TbsFramework/Scenes/Data/PersistentUnitStatus.cs) and specifies
the part of a unit's status that is not
changed directly by unit actions, though it can change over the course of a map and influence its actions, such as combat stats or
other abilities. More technically, each unit's instance of this status will not be duplicated wheenver a CPU-controlled army simulates
an action in order to select a potential action to perform. Both of the previous status resources must be unique per unit in a
running game, but the `_Ready` method of `Unit` ensures this by duplicating them. This does not happen in the editor itself, so it's
okay to use the same instance of a status resource for multiple units. A unit's [`Class`](src/TbsFramework/Scenes/Data/Class.cs)
specifies the assets used to display the unit on the map and has a `ClassData` property that can be used for additional persistent
status information that is shared among all units with the same `Class`. This property is never copied by the framework for any
reason.

Each of the above components inherits from [`UnitStatus`](src/TbsFramework/Scenes/Data/UnitStatus.cs), which only requires
that they provide information about how the unit can move around the map, including how far it can move and how much it costs
to move onto each type of terrain. By default, these values are added together to get the final value for a unit, with each
unit having optional `Move` and `UniqueTerrainModifiers` to override the calculated values, respectively, but the methods can
be overridden in inheritors of `PersistentUnitStatus` to compute these values in other ways.

#### CPU Control
If a `Unit` is part of a CPU-controlled `Army`, its `Behavior` property should be populated to provide the `AIController` information about
what the unit is allowed to do on its turn. There are three main types of `Behavior`s:
- [`StandBehavior`](src/TbsFramework/Scenes/Level/Control/Evaluation/StandBehavior.tscn): prevents a unit from moving, but it may
  still act
- [`MoveBehavior`](src/TbsFramework/Scenes/Level/Control/Evaluation/MoveBehavior.tscn): allows a unit to move to a new location to
  perform an action
- [`ConditionalBehavior`](src/TbsFramework/Scenes/Level/Control/Evaluation/ConditionalBehavior.tscn): provides a mechanism for the unit to change the way it acts
  during the level based on the evaluation of a `GridCondition`

`ConditionalBehavior` also allows for its `Behavior` selection to revert if its `GridCondition` stops being satisfied.

#### Indicating Unit Action Ranges
During a player-controlled faction's turn, the `PlayerController` managing that faction's units will emit the `ActionRangesUpdated`
signal to indicate the cells a unit in that faction can move on and perform actions on. These signals can be used to hightlight those
cells to convey this information to the player. In addition, the `toggle_danger_zone` action (see the end of this document) will cause
the `PlayerController` to emit the `AllyTraversableZoneUpdated`, `LocalDangerZoneUpdated`, and `GlobalDangerZoneUpdated` signals
to indicate additional cells to highlight so the player can see where opposing units can perform actions and where allied units
can move. Finally, while choosing the path a unit will move along, the `PlayerController` will emit the `PathUpdated` signal to
indicate the current-drawn path so it can be shown to the player.

### Defining Actions
Actions are defined using resources that derive from the [`UnitAction`](src/TbsFramework/Scenes/Level/Control/UnitAction.cs) class. This class defines
functions that its subclasses must implement that define:
- Constraints on which units are allowed to perform the action
- The cells in which a unit must occupy in order to be able to perform the action
- If the action requires a target and which cells can be targeted by units performing the action
- What happens when the action is performed

In this framework, actions are performed in two steps: first, compute the results of the action within the `UnitAction.Perform` method; second, update
the grid based on those results using `UnitAction.UpdateGrid`. This separation allows the objects on the grid to be used to display the results of the
action before actually applying them in case doing so changes them. This also makes it possible to preview those results before applying them (_Note:
this feature is not yet built in but is planned for the future_). `UnitAction.Perform` returns a `UnitActionResult` data structure that contains a
reference to the unit performing the action, the cell containing the target of the action, and another data structure specified by the developer that
contains the actual results of the action. This structure should be used by `UnitAction.UpdateGrid` to update the grid.

To make an action available for a map, it must be added to `LevelManager.AvailableActions`.

### Interacting with `AIController`
CPU-controlled units make use of the same `UnitAction`s that are available to the player. In order to facilitate `AIController` to make decisions about
these actions, subclasses of `UnitAction` must implement a `Simulate` method which performs the action and updates a copy of the grid with the result
which is then returned to the `AIController` for evaluation. `Perform` and `UpdateGrid` are not called by `AIController`, but are still called by
`LevelManager` during the CPU's turn just as they are during player-controlled turns.

`AIController` makes its decision on which action to perform using its `Selector` property. This must contain a subclass of the
[`ActionSelector`](src/TbsFramework/Scenes/Level/Control/Evaluation/ActionSelector.cs) resource which implements the `SelectAction` method,
which does the main work of choosing an action for the AI to perform as well as the actor, target, and movement destination. Additionally it has
a `GetDefaultUnit` method, which chooses a unit to move and end its turn in the case no actions are available to perform, and a `GetDefaultDestination`
method, which chooses the space for the selected unit to move to in that case. By default, the unit closest to an enemy will move as close as it
can to that enemy, but these methods can be overridden if that is not the desired behavior.

To facilitate decision-making, `ActionSelector` has an `Evaluators` property which takes a mapping of
[`ActionEvaluator`](src/TbsFramework/Scenes/Level/Control/Evaluation/ActionEvaluator.cs) onto a weight value that can be used to create an overall
value for an action. These evaluators simply produce a value for a grid state from the perspective of a faction which can be combined with the
assigned weight in the `Evaluators` property to get the overall action value. By default, the `ActionEvaluator` value is multiplied by its
weight and then the results of all the evaluators are added together to get the overall action value, but this behavior can be overridden or
not used at all if another algorithm is more suitable.  There are several predefined `ActionEvaluator`s available in this frameworkd that
can be found in src/TbsFramework/Scenes/Level/Control/Evaluation.

#### Action Regions
There is a built-in subclass of `UnitAction` for specifying actions that can only be performed in specific cells,
[`RegionUnitAction`](src/TbsFramework/Scenes/Level/Control/RegionUnitAction.cs). This resource is used to specify an action that can be
performed only in a set of spaces defined by a `TileMapLayer`. It can be configured to restrict the units that can perform the action,
further restrict them to only be able to perform the action once, and to allow it to only be performed once per cell in the defined region.
To aid with visually updating the region in that case, there is an additional specialization of `TileMapLayer`
available called
[`HighlightedRegion`](src/TbsFramework/Scenes/Rendering/HighlightedRegion.cs) which will automatically update when a once-per-cell
`RegionUnitAction` is performed to remove any cell in which the action is performed from the map. Normal `TileMapLayer`s can be used in
this case, but they will not be automatically updated.

### Connecting a Combat Scene
The combat scene is flexible and designed to support any kind of combat situation. Combat scenes should extend the
[`CombatScene`](src/TbsFramework/Scenes/Combat/CombatScene.cs) abstract class,
which only requires an implementation of an `Initialize()` method to indicate which units and actions will be in the animation, a `Start()` method to
initiate the combat sequence, and an `End` method to indicate the end. Implementations of the `End()` method should call
`SceneManager.ReturnToPreviousScene()` to return back to the map. This method can also be called anywhere else in the combat script to return to the
map at any time.  Nodes in the combat scene can extend [`CombatAnimations`](src/TbsFramework/Nodes/Components/CombatAnimations.cs), which provides
several methods that can be used to choreograph the combat sequence.

Once the combat scene is created, it can be connected to the `LevelManager` by assigning the path to the .tscn file to the `LevelManager`'s
`CombatScenePath` property. When a `Unit` initiates an interaction with another unit, the `LevelManager` will instantiate the `CombatScene` and switch
to it to play the combat sequence.

#### Playing Combat Animations on the Map
To play combat animations directly on the map instead of in a separate scene, give the `LevelManager` a child node that extends the `CombatController`
class.  Like with the separate scene, this node must implement the `Initialize()`, `Start()`, and `End()` methods, but it should indicate that the
combat animation is over simply by raising `CombatEnded` signal rather than calling any `SceneManager` methods. The `CombatController` can make use
of the methods provided by `UnitMapAnimations`, which is accessible via `UnitData.Renderer.Animations` to choreograph combat during the animation.

`LevelManager` will automatically play combat animations on the map if it has a `CombatController` child and either there is no `CombatScene` scene
assigned to it or if its `PlayCombatOnMap` property is set to `true`.

Note that combat results are computed by the `LevelManager` before beginning the combat sequence and automatically applied after finishing. The combat
controller should not make changes to the state of the map except to play the combat animations of the `UnitMapAnimations` instances if the combat
animation is to be played on the map and not in a separate scene.

### Controls
The framework uses the following input actions:
- `digital_move_up` (keyboard Up, dpad up), `digital_move_left` (keyboard Left, dpad left), `digital_move_down` (keyboard Down, dpad down),
  `digital_move_right` (keyboard key, dpad right): move the cursor in the indicated direction
- `analog_move_up` (left stick up), `analog_move_left` (left stick left), `analog_move_down` (left stick down), `analog_move_right` (left stick right):
  move the pointer in the indicated direction
- `accelerate` (keyboard Ctrl, gamepad right trigger): use with `digital_move_*` to skip cursor as far as it can go in the indicated direction or with
  `analog_move_*` to make the pointer move faster
- `select` (keyboard Space, gamepad south button, mouse left click): confirm a selection
- `cancel` (keyboard Esc, gamepad east button, mouse right click): cancel a selection
- `skip` (keyboard Esc, gamepad east button, mouse right click): skip through a unit's movement or CPU-controlled `Army`'s turn
- `previous` (keyboard Q, gamepad left shoulder, mouse thumb 1): cycle the cursor to the previous target or available unit
- `next` (keyboard E, gamepad right shoulder, mouse thumb 2): cycle the cursor to the next target or available unit
- `toggle_danger_zone` (keyboard C, gamepad north button, mouse middle click): toggle highlighted enemy's attack range, highlighted ally's movement
  range, or all enemies' attack range
- `digital_zoom_in` (keyboard Page Up, mouse wheel up), `digital_zoom_out` (keyboard Page Down, mouse wheel down), `analog_zoom_in` (right stick up),
  `analog_zoom_out` (right stick down): zoom map camera in or out

When controlling the pointer using the mouse or gamepad left stick, the cursor will automatically move to the cell the mouse is hovering over unless a
target for an action is being chosen, in which case it will only make the move if the pointer is hovering over a valid target.  Attempting to make a
selection when it isn't will cancel the target selection rather than confirm it.

In addition to the above input actions, the built-in UI input actions (`ui_left`, etc.) are used to control context menus. 

## Running the Demo
This project includes a demo that indicates how to set up a simple scene with the framework located in the "demo" directory. To run it,
open [DemoMap.tscn](demo/DemoMap.tscn) in the editor and click the "run current scene" button. There is no default scene set for this project.

For more information on the demo, see [its README](demo/README.md).
## License
This project uses the [MIT license](https://mit-license.org/), which means you can freely use it for any purpose, included commercial ones. If you
want to redistribute the code, you have to use the same license. The license only covers the source code, scenes, and node icons.  Assets used in
the demo have their own licenses which are included in their respective directories (all are CC0). Special thanks to Kenney (https://kenney.nl/)
and Ne Mene (https://ne-mene.itch.io/) for providing them.
