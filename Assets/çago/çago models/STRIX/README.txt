STRIX: Special Forces character
Unit: Special Response Group STRIX (night counter-terror), chest code SRG-7
Base skin: v2 (Body2.png + Head2.png, all black) from "default character", with the unit kit baked in
(emblem + tab on both arms, back panel, chest tape, helmet side patches).

Same layout as "default character":
  SOLDIER/STRIX.fbx      the default soldier, unchanged (rig, bind pose, M4 mesh on the right hand)
  SOLDIER/STRIX_Body.png  diffuse -> material polySurface1SG1 (body)
  SOLDIER/STRIX_Head.png  diffuse -> material polySurface1SG  (helmet, goggles, face)
  SOLDIER/STRIX_soldier_normal / _body_ao / _body_specular   body maps (shared with the default)
  SOLDIER/STRIX_head_normal / _head_ao / _head_specular      head maps (shared with the default)
  ARMS/                    first-person arms, unchanged copy of the default

The FBX still points at its original texture files (../Textures/Unity_soldier_*.tga), so assign the maps
to the two materials by hand after importing, as with the default model.
Source and rebuild scripts: Character Creation/SF_Skins.
