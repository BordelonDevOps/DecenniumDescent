# Campfire Ambush demo

Four level-4 companions—Paladin, Cleric, Soldier and Thief—approach a camp occupied by six CR2 Deep Dwarves. Prepare first, position the party, then fight in the rolled initiative order.

## Controls

| Input | Result |
|---|---|
| Click a portrait or press 1–4 | Select that companion |
| Double-click a party portrait | Select and focus the camera |
| Click the large selected portrait or press F | Focus the selected companion |
| Left-click reachable ground | Walk toward that position using available movement |
| Click a visible enemy | Use the selected companion's held basic weapon; approach first when a legal melee approach is available |
| Click an ability, then its target | Aim and confirm that ability; ground abilities target the ground |
| Hover an ability | Inspect its effect, cost and current unavailable reason |
| WASD / middle-mouse drag | Pan the camera |
| Q / E; mouse wheel | Rotate; zoom |
| Space / End turn | End the current turn when available |
| Escape / right-click | Close an open menu first; otherwise cancel current intent, including cancellable preparation for the selected companion |
| Top-right menu | Save, Load, Restart, combat log and enemy-turn setting |

The gold portrait marks selection; the acting companion has a separate turn cue. Dimmed abilities remain inspectable. `USED` and `WAIT` describe an already-spent allowance or an ability recharging. Target outlines distinguish a current valid choice, a possible melee approach and an unavailable target; a possible approach does not promise enough movement to reach it.

**Hide** and **Search** keep stable slots in **Common**, including while unavailable. Hover for the current reason; starting preparation does not replace their positions with other actions. Mercy responses use compact companion checkboxes followed by explicit confirmation; choose the intended recipients before confirming.

## Prepare the Soldier

1. Select the Soldier and click **Reload**. Inspect the loaded/reserve count and current equipment blocker.
2. If offered, use **Wait for next action** to reach the Soldier's next preparation action.
3. Choose **Remove shield**. This costs an Action and 6 seconds of game time. Then explicitly **Drop held shield** to free the loading hand; this handling takes 1 second.
4. Use **Wait for next action** again if required, then **Reload**. Reload costs an Action and 6 seconds; the initial successful load is **5 loaded / 25 reserve**.

These are separate paid choices. The game does not remove equipment or supply ammunition automatically. When exactly one reload is available, clicking Reload starts it directly; otherwise the setup choices explain what is needed.

Preparation shows a brief cancellable animation labeled with the actual game-time cost. Its progress bar is an animation, not a claim that six real-world seconds have elapsed. The existing clock command settles time and results at completion. **Pause/Resume** controls the animation; **Cancel** retains costs already paid. Opening the menu or switching away pauses automatic playback. Selecting another companion, saving or loading clears automatic intent; retained pending work requires an explicit **Resume**.

## Approach and fight

Select each companion and position them individually. The Thief's **Hide** is an explicit paid action, not permanent invisibility. Use the visible stone obstacles for concealment. Click **Leave safety** when ready. Detection can interrupt a movement step and start initiative before a destination is reached.

**Begin ambush…** lets you choose an opening action; it rolls initiative rather than granting a free attack. The opening target may remain unchosen until that companion's turn. Resolve any tie, stance or response choices presented, then move and attack when allowed.

For a spell or technique such as the Cleric's **Divine Smite**, select its icon and click a valid visible target. For **Consecrate**, select its icon and aim at the ground. The selected variant and actual resources still govern execution. Do not walk into the campfire casually: actual hearth contact and own-turn-start fire damage are connected.

Watch the movement readout. Movement spent before initiative still counts in the carried interval. For example, **Guarded limit: 25 ft; already spent: 26.8 ft** means no ordinary movement remains at that speed; it is not an inventory-weight warning. A stopped route or paused partial step does not refund movement. Finish a retained step before stationary preparation when instructed.

## Save and continue

Use **Menu → Save**, then **Load** to restore the saved encounter. Saving does not heal, refill ammunition or reset allowances. Loaded pending preparation stays pending until you explicitly resume or cancel it. **Restart** begins a new scenario; use Load to return to your saved one.

## Current limits

This is the bounded TEST_ONLY Campfire development demo. The supported action cards reflect connected capabilities, not complete class progression. Hide/Search during tactical combat, fractional special movement/Press destinations, and a distinct nonmovement Overwatch reveal trigger remain unsupported. Feint has not started. Full-fight, production and whole-engine completion are not claimed; GPT accepted this bounded source133 demo; owner visual approval remains open.
