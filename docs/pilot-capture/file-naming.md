# Pilot Capture file naming

Effective 24 December 2026. This is the current output contract, superseding
the Team Volume and new Team and Individuals filename examples in the
[November field update](field-output-november-2026.md).

## Operator-facing files

| Workflow | Filename, excluding extension | Example |
| --- | --- | --- |
| Print on Site, Team Only | Team, station/serial, optional color | `WildCats_10-01_Blue.jpg` |
| New Print on Site, Team and Individuals | Team, role slot, station/serial, selected poses, optional color | `WildCats_P01_10-01_team_secondary_Blue.jpg` |
| Team Volume normal export | Name, number, team, organization, station/serial, selected poses | `John_Doe_15_Tigers_League_A_10-01_team_secondary_banner.jpg` |

Team Only and Action naming are unchanged. Role slot codes retain the agreed
short forms: P01 onward for players, HC01 for Head Coach, AC01–AC04 for Assistant
Coaches, M01–M04 for Managers, T01–T04 for Trainers. A coach example is
`WildCats_HC01_10-02_team_Blue.jpg`.

Spaces and Windows-invalid characters in names become underscores. Blank fields
are omitted. Pose markers are consistently lowercase `team`, `secondary`,
`banner` in new Team and Individuals files and Team Volume normal exports.
Color spelling/case is preserved, with spaces removed: `_Blue`, `_DarkGreen`.
None adds no color marker. Team Volume currently has pose selections, without
print color indicators. JPG/PNG normal exports use the same filename stem.

The short station/serial remains part of every name to distinguish multiple
photos of the same subject, and photos taken on different capture PCs. It is
recorded per image and is stable across repeat exports. Use distinct station
codes on different PCs; clearing/cloning a database or reusing station codes
can restart/reuse identifiers. Existing different-content files are never
silently overwritten. Long descriptive prefixes are shortened while preserving
the station/serial and markers.

Team Volume uses the recorded subject first/last names, or their full display
name if separate names are unavailable. Number is the membership's roster number.
Team uses the mapped TEAMNAME, with group/class fallback where needed.
Organization comes from preserved roster columns, in priority order:
Organization, Organization Name, Organisation, Organisation Name, Club, Club Name;
then mapped LEAGUENAME, mapped SCHOOLNAME, or source League/League Name/School/
School Name. Headers ignore spaces/punctuation/case. Blank candidates are
skipped. No organization is invented if the roster lacks one. Age and class
are no longer added as separate Team Volume filename fields. Source values and
roster data remain intact.

## Poses and output

New print Team and Individuals jobs support explicit Secondary and Banner
buttons in addition to Team. Each role has at most one image per participant
slot. One image may hold multiple roles. Clicking the selected Secondary or
Banner removes it; choosing another replaces the prior choice. These optional
print poses are not assigned automatically. The first eligible image remains
Team automatically. Reject clears its roles; another eligible image becomes
Team. Staff and players have independent selections. Reopening a slot retains
its images and roles. Role/color changes rename an existing owned output file;
an acknowledged copy already consumed downstream is not published again.

All accepted print Team and Individuals images remain in one team folder.
Team Volume exports all non-rejected images once under
`<job export>/All Images/<team>/`, with `SPA.csv` in each team folder.
There is no separate `Team Photo Images` copy for Team Volume, for either JPG
or edited PNG export. SPA refers to the actual exported filename. Team Volume
and its shared portrait compatibility workspace persist the existing
`TeamAndIndividual` job type and use this export contract. No new job-type
discriminator is introduced; other job types retain their prior export layout.

Database IDs, managed originals, master `Original Images`, and batch-editing
`original photos` retain stable asset filenames. Edited PNGs still match their
originals by asset filename. Changing pose/roster information does not break
that association. Human-readable filenames apply to immediate print output and
normal job exports, not these internal/archive and extraction handoff files.

## Upgrade behavior

New fast jobs default to output version 3. Only Team and Individuals changes
its filename ordering; Team Only and Action retain their version 2 format.
Saved version 1/2 jobs retain their recorded layout and filenames. The UI
explains that a new job is needed for the role-first convention and optional
print poses. Migration 14 adds optional roles without changing output receipts,
role choices, or scheduling/camera data. No bulk moving or republishing occurs.
New Team Volume normal exports follow this contract even for existing jobs;
previous export folders are left intact.

## Verification

Regression coverage checks slot/field ordering and optional blanks, organization
priority, lowercase pose markers, role overlap/replacement/removal, rejection,
revisits, consumed-output acknowledgements, stable repeat exports, one copy per
Team Volume image in JPG and PNG, SPA filename agreement, long-name limits, and
version 13 → 14 role migration with unique role constraints.
