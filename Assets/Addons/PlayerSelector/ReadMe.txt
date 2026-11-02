Thanks for purchase "Player Selector" Add-on for MFPS 2.0 from Lovatto Studio.
Version 1.8.0

Required:--------------------------------------------------------------------------------------------------------------------------------------------------------

- Unity 2022.2++
- MFPS 2.0 v1.10.0++

Documentation:

- You can open the built-in documentation in the editor top navigation menu under:
  MFPS > Tutorials > Player Selector

Integration:

- After import the package in your MFPS 2.0 project go to (Top Bar) MFPS -> Addons -> PlayerSelector -> Enable (if is disable)
- Now choose between the two modes available for Character Selection mode: InLobby and InMatch:

    InMatch:
	   - Players select his operator/soldier character in match (after enter in a room) like in some games like OverWatch,RainBow Six, etc...
	    For integrate this mode go to -> (Unity Toolbar) MFPS -> Addons -> PlayerSelector -> InMatch Integration

   InLobby:
       - Players Select his operator/soldier character in the Lobby Menu, they select the one for each team and set a favorite team to use in
	     game modes of solo player, this mode is use in some games like Call Of Duty, Fortnite,etc...
		 For integrate this mode open the MainMenu Scene then in Unity Toolbar Go to MFPS -> Addons -> PlayerSelector -> InLobby Integration

- Ready!.



  Change Log:

1.8.0
Update: Compatibility with MFPS 2.0 v1.10.0
Add: 10 new player skins.
Improve: Using the new MFPS player skin system so now all the skins are in the same player prefab.
Fix: Gamepad pointer doesn't show in the InMatch player selector.
Improve: Now works in offline mode.

1.7.7
Improve: Fade in transition when swhitching to the selector menu in the InLobby mode.
Improve: Compatibility with the Player 3D Render mod.

1.7.6
Fix: Operators marked as hidden in the Unlockability info are shown in the operator selection menu.

1.7.5
Compatibility with MFPS 1.9.3

1.7.3
Improve: Now the InMatch mode doesn't require to be integrated in each map scene, the auto integration just need to be run once.
Fix: Error that happens when one of the selected players is removed from the AllPlayers list.
Fix: Default MFPS players where assigned in the opposite team.
Tweaks: To the InMatch selector UI.
Fix: Health bar stat in the InMatch UI selector always appear empty.

1.7.2
Add: Support for multiple bots player models per team.

1.7.1
Fix: Problems with the example player prefabs.

1.7
Compatibility with MFPS 1.9
Convert UI to Text Mesh Pro
Improve: Change from a single coin support to multi coin support.

1.6
Fix: InMatch player selector was not interact-able.
Change: Core implementation.

1.5.7
Improve: Add scrollbar to the InLobby player list.

1.5.6
Added: Build-in Documentation.
Fix: Player are able to select locked players without purchased.

1.5.5 (18/04/2020)
Compatibility with MFPS 1.7

1.5 (06/10/2019)
Add: InLobby Player Selector Menu (Optional), as request of some, now you can integrate player selector menu in lobby in order
to select the player one time in lobby instead of each time in a match.

1.4 (30/6/2019)
Improve: Now players are assigned in a global object.
Improve: Integrate with Shop system addon.

1.3.9
Require MFPS 1.4.5

1.3.5
Improve: Now when player change of team, the player selection will open again.

1.3:
Added player information like speed, regeneration speed, health, etc.. it's automatically calculate from the player prefab.

Animated player selection UI.
