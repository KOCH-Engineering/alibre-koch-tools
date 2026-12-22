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

## Idea: cut-outs for screws and nuts in printed parts (Henrik 2026-12-22)
- A tool that cuts the matching holes and pockets into a part: through hole, hole for self-cutting thread,
  counterbore for the head, hex and square nut pockets (also as a slot from the side) - with clearance for 3D printing.
- Prusa's own M3 values as a start (measured on Prusa parts, Prusa forum): through hole 3.286, hole for self-cutting
  thread 2.791, square nut pocket 5.600 x 2.150, hex nut pocket 5.456 across flats.
- Nuts measured by Henrik (Prusa M3nS): 5.4 x 5.4 x 1.7 - within DIN 562 (max 5.5 x 1.8). Parts stay at the nominal
  (max) size; the pocket adds the clearance.

## Colours - status 2026-12-22 evening
- Dark Mode Deuteranopia / Protanopia / Tritanopia: added to Alibre's own palette list at start and chosen again at
  start when it was the user's palette (Alibre looks for it before the add-on has added it: palette '' and white texts).
  Verified with a restart 20:17 ("palette '' -> 'Dark Mode Deuteranopia'").
- Switched off: choosing a palette from the add-on while designs are open (empty 3D view) and the KOCH canvas colour
  schemes (Alibre error in GeometryListener.checkCurrentLocation in a sketch). Next try: compare a scheme Alibre makes
  with New... against one made by the add-on, and never switch while a sketch is open.
- Fully defined sketch must never be black (black model edges hide it).
