# Frieren: Echoes of the Journey — New Game

Open this project folder with **Unity 2019.4.41f2** (`6b23d448b533`). Open `Assets/Scenes/GuildHub/GuildHub.unity` and press Play. Both Guild Hub and Village Forest are enabled in Build Settings, with Guild Hub first. If you already have a save, the game automatically resumes its saved area and position.

## Controls and exploration

- **WASD / arrow keys:** move the purple player.
- **E:** talk, accept quests, collect the ledger, hand in quests, or use a nearby entrance.
- **Space:** cast a short-range magic pulse in Village Forest.
- **B:** open the potion shop near the receptionist; press B again to close it.
- **I:** open or close inventory.
- **Q:** drink one health potion when injured, including while inventory is open.
- **N / New Game button:** open the confirmation to begin again.
- **Esc:** close dialogue, inventory or the shop, or cancel New Game.
- **F5:** save the current quest stage, area and player position.
- **F9:** load the most recent readable save, including its area and position.

The gold door at the **bottom of the Guild Hub** leads to Village Forest. Approach it and press E when the prompt appears. The **north entrance in Village Forest** returns to the guild. Arrival points are set back from the doors, and movement remains available after travel.

Village Forest is an editable scene with branching paths, trees, rocks, a pond and solid outer boundaries. The Forest Patrol slime appears on the eastern path once you accept its quest. The project uses the existing placeholder sprite and adds no packages.

## The ledger quest

1. Walk north to the brown desk. Green is the receptionist. Press E to talk and E again to accept.
2. Find the gold ledger in the southeast part of the Guild Hub at `(4, -2)`. Press E nearby to collect it.
3. Return to the desk, press E to talk, then E to hand it in. Press E once more to close the completed conversation.

The upper-left objective follows your progress in both areas. You may visit the forest before accepting, while searching, while carrying the ledger or after completion. Returning to the guild restores the appropriate ledger visibility and conversation.

## Forest Patrol

1. Complete the ledger quest, close its thank-you conversation, and speak to the receptionist again.
2. Press E to accept Forest Patrol. The reward is **25 coins**.
3. Enter Village Forest and follow the path east to the green slime.
4. Get close and tap Space to cast a magic pulse. Three successful hits defeat the slime. Pulses have a short cooldown and cannot hit through solid obstacles.
5. Watch for the slime's amber color and **incoming!** warning. Move away before the attack lands.
6. Return to the receptionist and press E to talk, then E to claim the reward.

The upper-center panel shows **HP and coins**. You have five health. After a hit, brief protection prevents repeated damage immediately. At zero health, you recover at the forest entrance with full health; quest progress and coins remain intact. An unfinished slime encounter starts again with full health after recovery or area reload. Once defeated for the quest, the slime stays defeated across area changes and restarts. The Guild Hub is a safe area.

The reward is granted once. Later conversations acknowledge that it has already been claimed.

## Inventory and the guild shop

1. Approach the receptionist and press **B** to open the guild potion shop. You can also press B during a conversation; the quest remains unchanged.
2. Press **E** in the shop to buy one health potion for **10 coins**. The Forest Patrol reward buys two potions and leaves five coins.
3. Close the shop with B or Esc. Press **I** to view owned potions, health and coins.
4. Press **Q** to restore up to **3 HP** using one potion. Healing is capped at five HP. A potion is kept if health is already full, and an empty bag cannot be used.

Inventory works in both areas. Movement, attacks and enemy attacks pause while inventory or the shop is open; closing the panel restores movement. Q can be used while inventory is open or during normal exploration. Close quest dialogue or the shop before drinking a potion. F5 can save from an open menu, and a successful F9 load closes it.

The upper-center HUD always shows potion quantity and the I/Q controls. Shop purchases cannot overspend coins or exceed the bag limit of 99 potions. Each purchase and potion use saves coins, item quantity and health together. Opening and closing menus does not change quest progress.

## Starting a new game

Click **New Game [N]** in the upper-right panel or press **N** in either area. The confirmation pauses movement and combat. Click **Start New Game [E]** or press **E** to confirm; click **Cancel [Esc]**, press **Esc**, or press **N** again to keep the current journey.

Confirming reloads the Guild Hub at its original starting point, resets both quests, removes coins and potions, and restores five HP. The ledger can be collected again and Forest Patrol can be accepted again. This also works when already in the Guild Hub. The option is available from inventory, the shop and conversations, and is briefly disabled during travel and defeat recovery.

New Game replaces the current save and its automatic recovery backup with the fresh journey. Before doing so, it retains the latest previous journey as `journey-v1.json.before-new-game` beside the save. That separate checkpoint is for manual recovery and is never loaded automatically. If the save cannot be written, the reset does not start; the confirmation reports the failure and allows retry or cancellation. Cancelling does not write a new save.

## Saving

There is one local save slot. Progress automatically saves on quest changes, purchases, potion use, damage, recovery, reward claims, area arrivals, application pauses and quitting. Quest stages, coins, potion counts, player health, area and position persist. The upper-right panel shows save/load controls and the latest result. Stopping and restarting Play Mode preserves progress.

The save remains `journey-v1.json` under Unity's `Application.persistentDataPath`, preserving the existing save location. With the current Windows project settings, that is `%USERPROFILE%/AppData/LocalLow/DefaultCompany/FrierenEchoesOfTheJourney/`. The contents now use format version 3. Version-2 saves retain quests, coins, health, area and position and begin with zero potions. Version-1 saves retain the ledger quest and location, with Forest Patrol unaccepted, full health, zero coins and zero potions. A `.bak` file retains the preceding save. Writes replace the main file atomically. If the main file is damaged, loading tries the backup. Unknown versions and invalid quest, health, currency or item values are rejected. A blocked or out-of-bounds saved position falls back to a clear arrival point.

Save files belong to the local player and are not included in the project ZIP. The verification command uses a separate scratch save and does not touch the player's save slot.

## Verification

Outside Play Mode, run **Frieren → Verify Connected Journey in Play Mode**. It verifies the original ledger quest and Guild Hub collisions, both entrances and arrival points, forest obstacles and paths, quest state across area round trips, manual save/load, backup recovery and safe-position fallback. It also exits and re-enters Play Mode, then confirms that a fresh runtime session restores the saved forest area and completed quest from disk.

Run **Frieren → Verify Forest Patrol in Play Mode** for the combat milestone. It starts from an isolated version-1 save to check migration, patrol acceptance, slime chasing and attack warnings, damage protection, defeat recovery, obstacle blocking, pulse cooldown and knockback, reward hand-in and duplicate prevention. A fresh Play Mode session then checks that both completed quests, the defeated slime, health and the 25 coins are restored from disk.

Run **Frieren → Verify Inventory and Shop in Play Mode** for the item milestone. It starts from a separate version-2 save and checks migration, purchases, insufficient funds, a full bag, full-health protection, capped healing, pause behavior during an incoming slime attack, area travel and loading. It then restarts Play Mode and confirms that a saved potion, spent coins and injured health are restored and usable.

Run **Frieren → Verify New Game in Play Mode** for the reset feature. It starts from an isolated advanced journey and checks confirmation, cancellation, blocked gameplay, conversations and menus, reset during both areas, save failure, the previous-journey checkpoint, automatic backup recovery, replayable quests, and a fresh Play Mode session.

**Frieren → Preview New Game Controls (Isolated Save)** opens an advanced scratch journey for manual keyboard and mouse checks. Stop Play Mode to end the preview and restore normal save selection. This was used to check N/E/Esc and all three buttons; observations are in `Validation/NewGame-interactive-check.txt`.

Verified in Unity **2019.4.41f2**: **102 New Game checks**, **98 inventory/shop checks**, **119 connected-journey checks** and **96 Forest Patrol checks** passed (**415 checks** total). Reports are in `Validation/NewGame-playmode-report.txt`, `Validation/InventoryShop-playmode-report.txt`, `Validation/ConnectedAreas-playmode-report.txt` and `Validation/ForestPatrol-playmode-report.txt`. Checks include rapid consecutive saves and saving/loading a briefly locked file. Quest, combat, shop, inventory and New Game screenshots are also in `Validation/`. The original single-area check is retained as `Validation/GuildHub-playmode-report.txt` for checkpoint history.

Verification calls the same interaction, item, combat, travel, reset and save/load methods as the keyboard handlers. The reset checks also invoke the HUD button actions. It leaves Unity in the saved Guild Hub scene outside Play Mode. Scratch fixtures live in `Validation/VerificationSaves/` and are excluded from version control and the delivery ZIP.

## Preserved work

The starting local project at `D:/Program Files/frieren/FrierenEchoesOfTheJourney` was inspected before the Guild Hub restoration. All 52 files in the three supplied ZIPs matched their extracted local counterparts. The original project and ZIPs on D: remain untouched.

The existing movement script, sprites, scenes, documents, package manifest, package lock and Unity version are preserved. The Guild Hub's player, receptionist, desk, ledger and door remain in place. New Game uses the existing uGUI package; this milestone adds no packages, scene rebuilds or new art requirements.

The previous milestone ZIPs remain beside this project. The latest checkpoint taken before New Game changes is `../Checkpoints/InventoryShop-before-new-game.zip`; earlier checkpoints are also preserved.

`Frieren → Build Connected Areas` was used once to create ordinary serialized scene objects. It refuses to replace an existing forest or rebuild an already-connected hub, preserving subsequent manual scene edits. Edit the saved scenes normally in Unity.

`Frieren → Add Forest Patrol Encounter` adds the combat component and slime without rebuilding the maps. It preserves an existing encounter if run again.
