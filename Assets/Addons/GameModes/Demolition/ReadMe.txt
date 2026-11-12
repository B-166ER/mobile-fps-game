Thanks for purchase Demolition MFPS Game Mode Addon.
Version 1.3.1

Get Started:

• Open the documentation by clicking in the above button or in the editor nav menu:
MFPS > Tutorials > Game Mode > Demolition > Documentation.
or the offline version in: Assets/Addons/GameModes/Demolition/documentation.html

How to Play:

• The game mode is similar to the classic Demolition/Bomb Defusal game mode Counter Strike style where one of the teams (Terrorist) have to plant a bomb in one the plant zones and the other team (Counter Terrorist)
  have to avoid that, terrorist team mission is plant the bomb and defend it until detonation finish, Counter Terrorist mission is prevent that, won the team that complete the mission or
  the team that kill every member of the enemy team (can't re-spawn until next round), the team that reach the maximum number of rounds wons, will be the winner of the game.


  Change Log:

1.3.1
Fix: The bomb disappear if the carrier player disconnect.
Improve: Use the MFPS core input indicator UI.
Add: Added Documentation.

1.3.0
Compatibility with MFPS 1.10.0
Added: Bomb Plant first person animation.
Improved: Rewrite the game mode event synchronization to be more robust.
Improved: Round win UI announcement.
Improved: Game Mode time management, added pre-game time and their own time manager script.
Fix: Bomb doesn't appear in the local player back in third person view.
Improved: Localized the game mode text.

1.2.5
Fix: Bomb plant indications UI are shown right after the detonation start if the player is inside the plant zone.
Fix: When a player leave the game it shows as if the local player die and doesn't update the players remaining correctly.

1.2.4
-Fix: Plant and Defuse buttons were not interactable.

1.2.3
-Fix: Next Round countdown text goes below 0
-Fix: Camera render issue that happens before respawn after finish a round.
-Fix: Bug that allows the last terrorist player to plant the bomb after die.

1.2.2
-Fix: Player leaves don't update the alive players count therefore rounds do not finish after a player leaves the game.
-Fix: Kill Cam doesn't spectate teammates.

1.2.1
-Fix: FinishRound() is called multiple times when the round finish by time up causing unexpected behave.
-Fix: Rounds are not properly synchronized when 'Direct To Map' join method is used.
-Fix: Final screen doesn't show up when the max number of rounds is reached.

1.2.0
-Improve: Use Text Mesh Pro
-Compatibility with MFPS 1.9++
-Fix: Rounds doesn't get synced for players that joined after the game have started.
-Fix: Non-Master Client players can move while countdown is active after the first round.
-Fix: Error when the a round finish by time up.

1.1.5
-Improve: Compatibility with MFPS 1.8.2

1.1.4
-Fix: Player can't move after plant the bomb.
-Improve: minor improvements

1.1.2
-Improve: Now the player can't move while plating or defusing the bomb.

1.1
-Add: Option to make counter-terrorist win by kill all the enemy team or defuse or just win by defuse the bomb.
-Change: Compatibility with MFPS 1.8
-Fix: Sometimes players avatars doesn't show up for the master client.

1.0.8
-Fix: https://www.lovattostudio.com/forum/viewtopic.php?f=60&p=10560#p10560

1.0.7
-IMPROVE: Added buttons for plant and defuse bombs (for mobile games).

1.0.5
-FIX: GameMode prefab has empty components.

1.0.4:
-FIX: BombAssignedMethod: 'Automatically Random' was not working.