Thanks for purchase Mobile Control for MFPS 2.0.
Version 1.8.0

Get Started:

  - Import the package in the MFPS 2.0 project.
  - Go to (toolbar) MFPS -> Addons -> MobileControl and click on 'Enable'
  - (In each map/room scene) Go to (toolbar) MFPS -> Addons -> MobileControl and click on 'Integrate'.
  - Ready.
  
Test:

  - For test the mobile controls you have two options: Build the game for IOS or android or use Unity Remote app for test from editor
    info about Unity Remote: https://docs.unity3d.com/Manual/UnityRemote5.html
    in editor still will work the PC controls.
	
Notes:

  - You may need set up the default sensitivity for the touch pad, you can do this in 'GameData' in MFPS Resources folder,
    also the default invert mouse options from the room settings menu.

  - For disable / enable Auto Fire feature, you can do it in 'GameData' -> AutoWeaponFire.
	

If you have any problem, feedback or question don't hesitate on contact:
http://www.lovattostudio.com/en/select-support/

Change Log:

1.8.0
Added: Touch-look response curve, Slower swipes favor precise aiming, Fast swipes provide stronger turning.
Improved: TouchPad camera movement is now frame-rate independent
Improved: Look-touch ownership remains locked to its originating finger, preventing camera jumps when another held finger remains onscreen.
Improved: Camera look claims only touches beginning within the configurable right half of the screen.

1.7.0
Add: Compatibility with MFPS v1.10.0
Improved: Now the integration only have to be run once instead of in each map scene.
Add: A new more intuitive weapon selector in the mobile controls.
Add: Weapon reload progress circular bar in the reload button.

1.6.2
Add: Compatibility with Side Leaning addon.

1.6.1
Add: Option to only apply the auto aim on fire to certain weapon types.

1.6.0
Add: Option to automatically aim/ads when press the fire button.
Add: Option to aim with the sniper when press the fire button and shoot when release the button for a better experience with the sniper gameplay.
Fix: Auto-Fire activates on teammates.

1.5.1
Improve: Add support for vehicle tank addon controller.

1.5.0
Compatibility with MFPS 1.9
Compatibility with Layout Customizer addon.

1.4.5
Add: Support for Vehicle: Car addon controller.

1.4
Improve: Now hide mobile buttons when the pause menu is open.
Fix: Mobile buttons keep showing when the final screen shows.
Fix: Single fire weapons shoot when touching button-up instead of input down.

1.3.2
Improve: Compatibility with MFPS 1.7.5
Fix: Players spawn aiming when get killed aiming.

Version 1.3 (01/31/2020)
Improve: Now fire button move with the touch position.
Fix: Fire prevent to player can move the player camera.
Improve: Automatic integration.
Note: Min Unity version raise to 2018.4

Version 1.2.5
Add: Chat button.
Fix: Joystick doesn't work on build when cursor is locked.
Improve: Now joystick maintains the same rotation ratio independent of the resolution.