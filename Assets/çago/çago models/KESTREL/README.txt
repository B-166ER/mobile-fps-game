KESTREL: Special Forces character
Unit: Task Force KESTREL (desert reconnaissance), chest code TF-K
Base skin: v1 (Body.png + Head.png, desert MARPAT) from "default character", with the unit kit baked in
(emblem + tab on both arms, back panel, chest tape, helmet side patches).

Same layout as "default character":
  SOLDIER/KESTREL.fbx      the default soldier, unchanged (rig, bind pose, M4 mesh on the right hand)
  SOLDIER/KESTREL_Body.png  diffuse -> material polySurface1SG1 (body)
  SOLDIER/KESTREL_Head.png  diffuse -> material polySurface1SG  (helmet, goggles, face)
  SOLDIER/KESTREL_soldier_normal / _body_ao / _body_specular   body maps (shared with the default)
  SOLDIER/KESTREL_head_normal / _head_ao / _head_specular      head maps (shared with the default)
  ARMS/                    first-person arms, unchanged copy of the default

The FBX still points at its original texture files (../Textures/Unity_soldier_*.tga), so assign the maps
to the two materials by hand after importing, as with the default model.
Source and rebuild scripts: Character Creation/SF_Skins.
