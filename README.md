# OrcNameBank

DFU 1.1.1 mod that gives orcs names. Vanilla DFU returns an empty name for name banks 8-10
(Monster1-3); this mod patches `NameHelper.FullName` (Harmony prefix) so bank 8 (Monster1) produces orc names. Banks 9 and 10 are untouched.

- In an NPCFR record set `"NameBank": 8`. Gender decides male/female names.
- Format: `Gortwog gro-Nagorm` (male) / `Atulg gra-Bagdub` (female), or `Gortwog the Brash` (25%).
- Name lists are the txt files in `Assets/Game/Mods/OrcNameBank/` (one entry per line); edit then rebuild the .dfmod.
- Names are deterministic per NPC (DFU seeds the RNG per NPC).
- Needs `StreamingAssets/Mods/0Harmony.dll` (same as DynamicPortraits).
- Source of names: https://en.uesp.net/wiki/Lore:Orc_Names

Build: put the OrcNameBank folder in `Assets/Game/Mods/`, import the .txt files as TextAssets (default), use Mod Builder.

## Optional: Orsinium commoners
Wandering commoners (mobile villagers) cannot be given a name bank by NPCFR; DFU names them from the region's default bank.
To give them orc names too, create an empty file `StreamingAssets/OrcNameBank_Orsinium.txt` (next to `StreamingAssets/Mods`) and restart the game.
Everyone in the Orsinium region (index 26) who uses the region's default bank then gets orc names. Off by default.
NPCs with an explicit other bank (for example a Dark Elf NPCFR record) are not touched.

## Note
Every NPCFR record with `"NameBank": 8` gets orc names, wherever it spawns. Use 8 only on orc records.
