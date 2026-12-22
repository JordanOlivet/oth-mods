# ADR-020 — A mod describes its settings with a tag read by name, without a reference to the menu

**Date**: 2026-12-22 · **Status**: accepted

A `ConfigEntry` holds a name, a type, a default, a description and at most a range or a list. The menu also needs a name per language, whether a text is a key or a pad button, and what to hide or fold.

## Decision

- A mod adds to its `ConfigDescription`'s tags one object whose type is named `ModSettingTag`, in any namespace. OTH.ModSettings reads its public fields by name, by reflection, so the mod neither references the menu nor changes without it.
- The fields, all optional: `string Name`, `string NameFr`, `string DescriptionFr`, `string SectionFr` (the French title of the entry's section, on any entry of it), `string Kind` (`key`, `keys` for a key that may hold modifiers, or `button`), `string[] Where` (for a key, the screens where it does something: `driving`, `map`, `garage` for the mechanic menu, `menus`, `photo`; everywhere when absent, so that the menu says which conflicts matter), `bool CanBeEmpty`, `bool Advanced`, `bool Hidden`, `bool Restart`, `string[] Choices`, `string[] ChoicesFr`, `double Min`, `double Max` (`NaN` when absent), `double Step` (`NaN` when absent).
- The entry's own declaration comes first where it says it: `AcceptableValueRange` and `AcceptableValueList` win over `Min`, `Max` and `Choices`.
- A field that is missing or of another type is ignored; another type logs a warning that names the entry.
- The source of the tag is one file, `build/ModSettingTag.cs`, linked into each of our mods; another author can copy it.
- It describes only: no action, live value or linked setting until a mod needs one.

## Rejected alternatives

- A shared DLL with the attribute: one more file to install, and a mod that fails without it.
- The tag of BepInEx's ConfigurationManager (`ConfigurationManagerAttributes`): it has no language, no key kind and no restart mark, and none of the players' mods uses it.
