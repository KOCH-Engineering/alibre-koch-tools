# KOCH Tools – TODO

## Screw
- Verified on Alibre 29 (2026-12-22): lengths in cm, revolve angle in radians, socket from the top, helical cut needs the part in its own window and a reference line in the profile sketch as axis, material "Stainless steel (18Cr-8Ni)" found. Still to check: right-hand thread.
- With Alibre Safe, SaveAs to a Windows folder is refused - SaveAll is used. When the assembly is saved, Alibre copies the screw into the project in Safe (FILE->SAFE). Better: save screws once in a Safe library (e.g. Alibre Safe/Libraries/KOCH Screws) - find out whether AlibreX can save there.
- Hexagon socket: cone at the bottom (118°) and a small chamfer at the top.
- Other heads later: ISO 10642 countersunk, ISO 7380 button head; nuts (ISO 4032), washers (ISO 7089), heat-set inserts.

## Colour palette
- Screenshots of the same model in every palette (selected face, edge under the mouse, constraint with error) → real colours → tune the test levels.
- Alibre keeps the choice in `%APPDATA%\Alibre Design\<user>\User.NET.profile_<version>` as "Alibre Skin Palette". Only read it – never write it.

## Ideas
- Release the Alibre licence key, so it can be used on another computer (allowed by Alibre).

## Installers (all four add-ons)
- A silent install (/S) while Alibre runs used to wait a minute without showing anything. KOCH Tools now waits 10 s
  and then always shows "Alibre Design is running … Retry". Do the same in 3Dconnexion Keys, Export Parts and
  Send to Slicer at their next release.
