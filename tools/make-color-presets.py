# Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.
"""Writes GMP's shipped colour presets, "Default" (light), "DefaultDark" and the extra themes (THEMES), into
src/Grt.PluginHost/ColorPresets.cfg (GRT's cfg format, empty descriptions), and a short plain-English label per colour
key into src/Grt.PluginHost/ColorPresetLabels.txt (the descriptions a .colortheme export carries).
Each preset is a small palette of roles (window, panel, text, accent, pressure, ...); every colour key is given a role.
The script checks that every text role reads on the backgrounds it is drawn on (WCAG contrast 4.5:1 or more; 3:1 for
Gordon's Classic, see MIN_CONTRAST) and stops without writing when one does not.
An extra theme is Default or DefaultDark with some roles changed (its own colours, GMP's values).
Standard library only. Run: python3 -I tools/make-color-presets.py   (--check: compare with the files, write nothing)"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "src", "Grt.PluginHost")
CFG = os.path.join(OUT, "ColorPresets.cfg")
LABELS = os.path.join(OUT, "ColorPresetLabels.txt")

# the toolbar icon colours (tools/make-lucide-icons.py)
BLUE, ORANGE, GREEN, RED = "#2979d6", "#eb7d23", "#34a853", "#d43c37"
AMBER, SLATE, TEAL, PURPLE = "#d99a1e", "#5f6c7e", "#1f9a9a", "#6a5acd"

# role: (light, dark). The dark surfaces, text and accent are Themes/GrtTheme.axaml's; the diagram roles are the
# chart's palettes (ChartPainter reads them back from the presets).
ROLES = {
    # surfaces
    "window":           ("#f5f6f8", "#16191e"),
    "panel":            ("#eceef1", "#232830"),
    "header":           ("#dde2e8", "#353c47"),
    "raised":           ("#f9fafb", "#303741"),   # a button
    "raised_hover":     ("#e3eefa", "#3a4350"),
    "sunken":           ("#d5dae0", "#262c35"),
    "pressed":          ("#c9dcf2", "#44505f"),
    "input":            ("#ffffff", "#2b313a"),
    "paper":            ("#ffffff", "#1e2229"),   # a diagram, a report page
    "plot":             ("#ffffff", "#262b33"),   # a diagram's plot area, a drawing
    "block":            ("#f4f6f8", "#2a3038"),   # a code block, a structure
    "tip":              ("#fbfcfd", "#12151a"),   # a mouse tip, the inspector
    "note":             ("#fff8d6", "#3a3524"),
    "note_border":      ("#e8d98a", "#5c5230"),
    "list":             ("#ffffff", "#262b33"),
    "list_alt":         ("#f4f6f8", "#2a3038"),
    "group":            ("#e3e8ee", "#1d2128"),   # a charge row
    "group_alt":        ("#e8ecf1", "#20252c"),
    "stats":            ("#eef2f6", "#2c323b"),
    "stats_alt":        ("#f1f4f8", "#2f353f"),
    "sel_focus":        ("#cfe2f7", "#2c5687"),   # the selected row, focused
    "sel_idle":         ("#dfe3e8", "#3a4250"),
    "mark":             ("#fff1b8", "#5c4d1e"),   # a marked row
    "rubber":           ("#fbe3cc", "#5a3a1c"),
    "selection":        ("#1f6bc4", "#2f6fb0"),   # strong selection, white text on it
    "on_selection":     ("#ffffff", "#ffffff"),
    "update":           (PURPLE, PURPLE),
    "inactive_tab":     ("#e4e7eb", "#16191e"),
    "project_tab":      ("#d6e6f7", "#1f3a5a"),
    "project_tab_off":  ("#e9f0f8", "#12161b"),
    "scroll_track":     ("#e9ecef", "#1b1f25"),
    "scroll_track_hi":  ("#dde1e6", "#22272e"),
    "scroll_border":    ("#d5dae0", "#2a3038"),
    "scroll_button":    ("#dde1e6", "#2b313a"),
    "scroll_button_hi": ("#cdd3da", "#3a4350"),
    "scroll_thumb":     ("#b7bec7", "#4a5462"),
    "scroll_thumb_hi":  ("#8c96a3", "#6b7685"),
    "thumbnail":        ("#c3c9d1", "#12151a"),
    # lines
    "border":           ("#c3c9d1", "#3a414c"),
    "border_strong":    ("#8c96a3", "#59626f"),
    "border_light":     ("#ffffff", "#2b313a"),
    "grid":             ("#dde1e6", "#30363f"),
    "grid_strong":      ("#b7bec7", "#4a525e"),
    "stripe_dark":      ("#26313d", "#26313d"),
    "stripe_light":     ("#e8eef5", "#e8eef5"),
    # text
    "text":             ("#1f2328", "#e6e6e6"),
    "text_strong":      ("#000000", "#ffffff"),
    "muted":            ("#545e6b", "#9aa3ae"),
    "derived":          ("#6b7480", "#7c8590"),   # lines: the diagram's cursor and markers
    "band_text":        ("#464e5a", "#c8c8c8"),   # the diagram's Pmax lines' text
    "disabled":         ("#9aa3ae", "#6b7480"),
    "accent":           (BLUE, "#4fa3e0"),
    "link":             ("#1a5fb4", "#4ea1ff"),
    "geometry":         ("#1d4f8f", "#ffffff"),   # a length or volume in a list
    "error":            ("#c62828", "#f07272"),
    "warning":          ("#8a6100", "#f2c94c"),
    "changed":          ("#9a5200", "#f2a93b"),
    "changed_dim":      ("#b8742d", "#b07a35"),
    "good":             ("#2a7330", "#6cc070"),
    "notify":           (ORANGE, ORANGE),
    "highlight":        (ORANGE, "#f2a93b"),
    "quote":            ("#6a4c93", "#c5a3e6"),
    # what the diagrams draw
    "pressure":         ("#b3261e", "#e87c7c"),
    "pressure_soft":    ("#f4c3c0", "#6b3a3a"),
    "velocity":         ("#2b50aa", "#8c8cf0"),
    "velocity_soft":    ("#c3cdee", "#3e3e78"),
    "energy":           ("#136f6f", "#50c0c0"),
    "energy_soft":      ("#b4dcdc", "#2c5c5c"),
    "force":            ("#8a4b14", "#d9a77a"),
    "time":             ("#5c5340", "#d8d0a0"),
    "zone_over":        ("#fbdada", "#4d2c33"),   # above Pmax
    "zone_15":          ("#fde6d4", "#4a3529"),
    "zone_25":          ("#fdf3d3", "#403d2a"),
    "series_red":       (RED, "#f07272"),
    "series_green":     (GREEN, "#6cc070"),
    "series_blue":      (BLUE, "#6fb3ea"),
    "series_purple":    (PURPLE, "#b39ddb"),
    "series_pink":      ("#c2185b", "#f48fb1"),
    "series_cyan":      ("#0b84b5", "#7fd6f5"),
    "ink_black":        ("#000000", "#000000"),
    "ink_white":        ("#ffffff", "#ffffff"),
    # the burn rate chart and ratings
    "burn_fast":        ("#fbe0de", "#5a2f33"),
    "burn_mid":         ("#fbf1d0", "#545030"),
    "burn_slow":        ("#ddf1df", "#2f5233"),
    "rating_low":       ("#e8736f", "#8f3431"),
    "rating_mid":       ("#ecc94b", "#8f7a1c"),
    "rating_high":      ("#6cc070", "#3c7f3f"),
    # the powder search's deviation steps, best to worst
    "dev_00":           ("#1b7a19", "#8fe08c"),
    "dev_01":           ("#377a14", "#a3dc86"),
    "dev_03":           ("#557311", "#c8dc8a"),
    "dev_05":           ("#8c6009", "#e8c88c"),
    "dev_10":           ("#b03030", "#ec9a9a"),
    "dev_20":           ("#7a3fb5", "#c9a3f2"),
    # the cartridge drawing
    "brass":            ("#d9b26f", "#9c7330"),
    "copper":           ("#e8a990", "#8f4a2c"),
    "case_shot":        ("#3b5bdb", "#3553b0"),
    "chamber_line":     ("#1f2328", "#a9cdf0"),
    "stock":            ("#1d4f8f", "#1d3f66"),
    "dim":              ("#4a5a6e", "#a7b0bb"),
    "pick":             (GREEN, "#6fdc8c"),
    "shape":            ("#3a414c", "#6b7480"),
    # code and help pages
    "code_comment":     ("#5f6875", "#959ea8"),
    "code_keyword":     ("#7a3fb5", "#d2a8ff"),
    "code_number":      ("#5b3fb5", "#7cc6d6"),
    "code_float":       ("#a3369e", "#e6a0dc"),
    "code_string":      ("#7a5c00", "#e6d27a"),
    "code_symbol":      ("#c62828", "#f28b82"),
    "code_paren":       ("#1a5fb4", "#f2b06b"),
    "code_pragma":      ("#157a7a", "#9fe0dc"),
    "autocomplete":     ("#fff8d6", "#3a3524"),
    "icon":             (BLUE, "#e6e6e6"),
    "icon_fade":        ("#1d4f8f", "#2c4560"),
    "icon_hover":       (ORANGE, "#f2a93b"),
    "icon_hover_fade":  ("#a3501a", ORANGE),
    # shot groups are drawn on target pictures: the same in both
    "shot_ok":          ("#2e9d47", "#5fd068"),   # a shot's mark in the measurement list
    "shot_flyer":       (RED, "#ff6b66"),
    "shot_bg":          ("#20252c", "#20252c"),
    "shot_border":      ("#4a525e", "#4a525e"),
    "shot_group":       ("#4cd964", "#4cd964"),
    "shot_out":         ("#ff5a52", "#ff5a52"),
    "shot_es":          ("#ffd23f", "#ffd23f"),
    "shot_inactive":    ("#b7bec7", "#b7bec7"),
    "shot_poa":         ("#ff7ad9", "#ff7ad9"),
    "shot_soft":        ("#c3c9d1", "#c3c9d1"),
    "shot_highlight":   ("#ffb35c", "#ffb35c"),
    "shot_line":        ("#eef0f3", "#eef0f3"),
    "shot_note":        ("#2f5fb3", "#2f5fb3"),
    "shot_wave":        ("#7fd6f5", "#7fd6f5"),
    "shot_sd1":         ("#cfd5dc", "#cfd5dc"),
    "shot_sd2":         ("#b7bec7", "#b7bec7"),
    "shot_sd3":         ("#9aa3ae", "#9aa3ae"),
    "shot_selected":    ("#ffe680", "#ffe680"),
    "shot_text":        ("#dde1e6", "#dde1e6"),
}


# The extra shipped themes: (name, base, roles changed). base 0 builds on Default's roles, 1 on DefaultDark's.
# Default and DefaultDark stay ids 0 and 1; these follow them, and the cfg line carries their standard (light or dark).
CLASSIC = {   # Gordon's Classic: the dark slate look of Gordon's Reloading Tool (matched by eye from a screenshot)
    "window": "#1f252e", "panel": "#2d3643", "header": "#2d3643", "raised": "#394454", "raised_hover": "#435066",
    "sunken": "#252c38", "pressed": "#4b5b70", "input": "#252c38", "paper": "#2e3744", "plot": "#2e3744",
    "block": "#252c38", "tip": "#181e25", "note": "#181e25", "note_border": "#4c535e", "list": "#394454",
    "list_alt": "#3d495c", "group": "#212831", "group_alt": "#232a34", "stats": "#28323c", "stats_alt": "#2b3540",
    "sel_focus": "#3d6b9a", "sel_idle": "#4b5b70", "mark": "#5c4d1e", "selection": "#637690",
    "inactive_tab": "#181e25", "project_tab": "#2d3643", "project_tab_off": "#1f252e",
    "scroll_track": "#252c38", "scroll_track_hi": "#2d3643", "scroll_border": "#2d3643", "scroll_button": "#2d3643",
    "scroll_button_hi": "#394454", "scroll_thumb": "#4b5b70", "scroll_thumb_hi": "#637690", "thumbnail": "#181e25",
    "border": "#4c535e", "border_strong": "#637690", "border_light": "#394454", "grid": "#3c4554",
    "grid_strong": "#4c535e",
    "text": "#f4f5f6", "text_strong": "#ffffff", "muted": "#bababb", "derived": "#8092aa", "band_text": "#bfbfbf",
    "disabled": "#8092aa", "accent": "#51a0e1", "link": "#8cc0ee", "geometry": "#ffffff", "icon": "#e6e6e6",
    "error": "#f47978", "warning": "#efdb9d", "changed": "#e9ae79", "changed_dim": "#b08660", "good": "#66a866",
    "highlight": "#e9ae79", "notify": "#e9ae79",
    "pressure": "#df9b9c", "pressure_soft": "#965250", "velocity": "#8a8acf", "velocity_soft": "#4a4a78",
    "energy": "#88bebe", "energy_soft": "#3f5f5f", "force": "#d9a77a", "time": "#d1cca6",
    "zone_over": "#50364f", "zone_15": "#503636", "zone_25": "#4b5b70",
    "series_red": "#fd7e7e", "series_green": "#66a866", "series_blue": "#8a8acf", "series_purple": "#b39ddb",
    "series_pink": "#f48fb1", "series_cyan": "#88bebe",
}
AMBER_DARK = {   # Amber Dark: near black with an amber accent and bright, clear diagram lines
    "window": "#0a0c0f", "panel": "#111418", "header": "#1b2027", "raised": "#1b2027", "raised_hover": "#232931",
    "sunken": "#0e1114", "pressed": "#3a2c14", "input": "#14181d", "paper": "#111418", "plot": "#0e1013",
    "block": "#171b21", "tip": "#171b21", "note": "#2a2316", "note_border": "#5a4520", "list": "#111418",
    "list_alt": "#151920", "group": "#1a1f26", "group_alt": "#1d222a", "stats": "#1f2329", "stats_alt": "#22272e",
    "sel_focus": "#3d2c10", "sel_idle": "#262b33", "mark": "#4a3a14", "rubber": "#4a3216",
    "selection": "#f5a742", "on_selection": "#1b1203", "update": "#f5a742",
    "inactive_tab": "#0d0f12", "project_tab": "#2c2214", "project_tab_off": "#15130f",
    "scroll_track": "#0e1114", "scroll_track_hi": "#14181d", "scroll_border": "#20252d", "scroll_button": "#1b2027",
    "scroll_button_hi": "#262c35", "scroll_thumb": "#2f3641", "scroll_thumb_hi": "#4a5260", "thumbnail": "#0a0c0f",
    "border": "#20252d", "border_strong": "#2f3641", "border_light": "#1b2027", "grid": "#1c2027",
    "grid_strong": "#2f3641",
    "text": "#eceef2", "text_strong": "#ffffff", "muted": "#98a0ae", "derived": "#828a96", "band_text": "#c8cdd4",
    "disabled": "#616976", "accent": "#f5a742", "link": "#f5b45c", "geometry": "#f2cf96", "changed": "#f2a93b",
    "good": "#35c99a", "warning": "#ebd34b", "error": "#ff6352", "highlight": "#f5a742",
    "icon": "#d6d9de", "icon_fade": "#3a3020", "icon_hover": "#f5a742", "icon_hover_fade": "#a86a1c",
    "pressure": "#ff6352", "pressure_soft": "#4d2420", "velocity": "#58bdf5", "velocity_soft": "#1d3a4d",
    "energy": "#35c99a", "energy_soft": "#17402f", "force": "#e0a874",
    "zone_over": "#3d1a18", "zone_15": "#3a2614", "zone_25": "#33301a",
    "series_red": "#ff6352", "series_green": "#35c99a", "series_blue": "#58bdf5", "series_purple": "#7088ff",
    "series_pink": "#e07bb8", "series_cyan": "#5fd6e8",
}
TOKYO_NIGHT = {   # Tokyo Night: the "Night" palette of the Tokyo Night VS Code theme (MIT, see NOTICE)
    "window": "#16161e", "panel": "#1a1b26", "header": "#1f2335", "raised": "#292e42", "raised_hover": "#2f3549",
    "sunken": "#14141b", "pressed": "#2e3c64", "input": "#14141b", "paper": "#1a1b26", "plot": "#16161e",
    "block": "#1e202e", "tip": "#24283b", "note": "#1f2335", "note_border": "#3b4261", "list": "#1a1b26",
    "list_alt": "#1d1e2b", "group": "#1f2335", "group_alt": "#222639", "stats": "#1e202e", "stats_alt": "#212433",
    "sel_focus": "#283457", "sel_idle": "#232433", "mark": "#3a3220", "rubber": "#2c3a5e",
    "selection": "#7aa2f7", "on_selection": "#16161e", "update": "#7aa2f7",
    "inactive_tab": "#16161e", "project_tab": "#292e42", "project_tab_off": "#1a1b26",
    "scroll_track": "#16161e", "scroll_track_hi": "#1a1b26", "scroll_border": "#101014", "scroll_button": "#1f2335",
    "scroll_button_hi": "#292e42", "scroll_thumb": "#3b4261", "scroll_thumb_hi": "#545c7e", "thumbnail": "#16161e",
    "border": "#101014", "border_strong": "#3b4261", "border_light": "#1f2335", "grid": "#232433",
    "grid_strong": "#3b4261",
    "text": "#c0caf5", "text_strong": "#e0e6ff", "muted": "#a9b1d6", "derived": "#9aa5ce", "band_text": "#a9b1d6",
    "disabled": "#565f89", "accent": "#7aa2f7", "link": "#7dcfff", "geometry": "#e0af68", "changed": "#ff9e64",
    "good": "#9ece6a", "warning": "#e0af68", "error": "#f7768e", "highlight": "#bb9af7",
    "icon": "#c0caf5", "icon_fade": "#292e42", "icon_hover": "#7aa2f7", "icon_hover_fade": "#3d59a1",
    "pressure": "#f7768e", "pressure_soft": "#4a2633", "velocity": "#7aa2f7", "velocity_soft": "#25345a",
    "energy": "#9ece6a", "energy_soft": "#2c3d22", "force": "#ff9e64",
    "zone_over": "#3f1f2c", "zone_15": "#3d2a20", "zone_25": "#2a3046",
    "series_red": "#f7768e", "series_green": "#9ece6a", "series_blue": "#7aa2f7", "series_purple": "#bb9af7",
    "series_pink": "#ff79c6", "series_cyan": "#7dcfff",
}
DRACULA = {   # Dracula: the Dracula theme's published palette (MIT, see NOTICE)
    "window": "#21222c", "panel": "#282a36", "header": "#343746", "raised": "#44475a", "raised_hover": "#4d5066",
    "sunken": "#191a21", "pressed": "#525a82", "input": "#21222c", "paper": "#282a36", "plot": "#21222c",
    "block": "#2c2e3b", "tip": "#44475a", "note": "#343746", "note_border": "#6272a4", "list": "#282a36",
    "list_alt": "#2a2c38", "group": "#343746", "group_alt": "#373a4a", "stats": "#343746", "stats_alt": "#383b4c",
    "sel_focus": "#44475a", "sel_idle": "#383a4a", "mark": "#4b4a2d", "rubber": "#4a3a5a",
    "selection": "#bd93f9", "on_selection": "#191a21", "update": "#bd93f9",
    "inactive_tab": "#191a21", "project_tab": "#44475a", "project_tab_off": "#21222c",
    "scroll_track": "#21222c", "scroll_track_hi": "#282a36", "scroll_border": "#191a21", "scroll_button": "#343746",
    "scroll_button_hi": "#44475a", "scroll_thumb": "#44475a", "scroll_thumb_hi": "#6272a4", "thumbnail": "#191a21",
    "border": "#191a21", "border_strong": "#6272a4", "border_light": "#343746", "grid": "#343746",
    "grid_strong": "#44475a",
    "text": "#f8f8f2", "text_strong": "#ffffff", "muted": "#b4b9d6", "derived": "#a3acd9", "band_text": "#e0e0e0",
    "disabled": "#6272a4", "accent": "#bd93f9", "link": "#8be9fd", "geometry": "#f1fa8c", "changed": "#ffb86c",
    "good": "#50fa7b", "warning": "#f1fa8c", "error": "#ff6e6e", "highlight": "#ff79c6",
    "icon": "#f8f8f2", "icon_fade": "#44475a", "icon_hover": "#bd93f9", "icon_hover_fade": "#6c4f9c",
    "pressure": "#ff6e6e", "pressure_soft": "#4d2630", "velocity": "#8be9fd", "velocity_soft": "#24485a",
    "energy": "#50fa7b", "energy_soft": "#1f4a30", "force": "#ffb86c",
    "zone_over": "#4a2236", "zone_15": "#45302a", "zone_25": "#3a3c50",
    "series_red": "#ff5555", "series_green": "#50fa7b", "series_blue": "#8be9fd", "series_purple": "#bd93f9",
    "series_pink": "#ff79c6", "series_cyan": "#80ffea",
}
MACOS_MODERN = {   # macOS Modern: the "Ventura Xcode" dark palette of the macOS Modern VS Code theme (MIT, see NOTICE)
    "window": "#353333", "panel": "#232222", "header": "#403e3e", "raised": "#403e3e", "raised_hover": "#4a4848",
    "sunken": "#1e1d1d", "pressed": "#2a5478", "input": "#2c2c2b", "paper": "#232222", "plot": "#2c2c2b",
    "block": "#2c2c2b", "tip": "#403e3e", "note": "#353333", "note_border": "#515151", "list": "#232222",
    "list_alt": "#282727", "group": "#353333", "group_alt": "#383636", "stats": "#2c2c2b", "stats_alt": "#302f2f",
    "sel_focus": "#464646", "sel_idle": "#3a3838", "mark": "#4a4224", "rubber": "#2a4a6e",
    "selection": "#0a5fd0", "on_selection": "#ffffff", "update": "#0a5fd0",
    "inactive_tab": "#2c2c2b", "project_tab": "#403e3e", "project_tab_off": "#2c2c2b",
    "scroll_track": "#232222", "scroll_track_hi": "#2c2c2b", "scroll_border": "#101010", "scroll_button": "#353333",
    "scroll_button_hi": "#403e3e", "scroll_thumb": "#5a5858", "scroll_thumb_hi": "#6e6e6e", "thumbnail": "#1e1d1d",
    "border": "#101010", "border_strong": "#515151", "border_light": "#3e3c3c", "grid": "#353333",
    "grid_strong": "#515151",
    "text": "#dcdcdc", "text_strong": "#ffffff", "muted": "#b4b4b4", "derived": "#b0b0b0", "band_text": "#dedede",
    "disabled": "#777777", "accent": "#4da3ff", "link": "#6bdfff", "geometry": "#d8c87c", "changed": "#cc9767",
    "good": "#32d74b", "warning": "#ffc501", "error": "#ff7a70", "highlight": "#fe7ab2",
    "icon": "#dedede", "icon_fade": "#403e3e", "icon_hover": "#128cff", "icon_hover_fade": "#2a5478",
    "pressure": "#fe8170", "pressure_soft": "#4a2a26", "velocity": "#5aa9ff", "velocity_soft": "#1f3550",
    "energy": "#abf2e4", "energy_soft": "#2e4540", "force": "#cc9767",
    "zone_over": "#4a2626", "zone_15": "#4a3a22", "zone_25": "#2e3a4a",
    "series_red": "#ff453a", "series_green": "#32d74b", "series_blue": "#128cff", "series_purple": "#b181ec",
    "series_pink": "#fe7ab2", "series_cyan": "#6bdfff",
}
WINTER_IS_COMING = {   # Winter is Coming: the Dark Blue palette of the Winter is Coming VS Code theme (MIT, see NOTICE)
    "window": "#010e1a", "panel": "#011627", "header": "#112233", "raised": "#0d304d", "raised_hover": "#123b5c",
    "sunken": "#010e1a", "pressed": "#0a4a6e", "input": "#0b253a", "paper": "#011627", "plot": "#0b2942",
    "block": "#0b2942", "tip": "#112233", "note": "#0b253a", "note_border": "#5f7e97", "list": "#011627",
    "list_alt": "#031b2e", "group": "#0b253a", "group_alt": "#0e293f", "stats": "#0b2942", "stats_alt": "#0e2d47",
    "sel_focus": "#103362", "sel_idle": "#0e293f", "mark": "#3a3a1a", "rubber": "#0c4994",
    "selection": "#219fd5", "on_selection": "#011627", "update": "#219fd5",
    "inactive_tab": "#010e1a", "project_tab": "#0d304d", "project_tab_off": "#011627",
    "scroll_track": "#011627", "scroll_track_hi": "#0b253a", "scroll_border": "#122d42", "scroll_button": "#0b253a",
    "scroll_button_hi": "#0d304d", "scroll_thumb": "#084d81", "scroll_thumb_hi": "#0c5f9e", "thumbnail": "#010e1a",
    "border": "#122d42", "border_strong": "#5f7e97", "border_light": "#0e293f", "grid": "#0e293f",
    "grid_strong": "#1d4466",
    "text": "#a7dbf7", "text_strong": "#d6eeff", "muted": "#87a9cb", "derived": "#8fb3d6", "band_text": "#bce7ff",
    "disabled": "#5f7e97", "accent": "#219fd5", "link": "#00bff9", "geometry": "#f7ecb5", "changed": "#ec9cd2",
    "good": "#8dec95", "warning": "#ffca28", "error": "#ff6e6b", "highlight": "#d29ffc",
    "icon": "#a7dbf7", "icon_fade": "#0d304d", "icon_hover": "#219fd5", "icon_hover_fade": "#03648a",
    "pressure": "#ff6e6b", "pressure_soft": "#3a1a24", "velocity": "#00bff9", "velocity_soft": "#06324d",
    "energy": "#8dec95", "energy_soft": "#163a2a", "force": "#f7ecb5",
    "zone_over": "#3a1626", "zone_15": "#33301a", "zone_25": "#0e2d4a",
    "series_red": "#ef5350", "series_green": "#8dec95", "series_blue": "#87aff4", "series_purple": "#d29ffc",
    "series_pink": "#ec9cd2", "series_cyan": "#7fdbca",
}
THEMES = [("Gordon's Classic", 1, CLASSIC), ("Amber Dark", 1, AMBER_DARK), ("Tokyo Night", 1, TOKYO_NIGHT),
          ("Dracula", 1, DRACULA), ("macOS Modern", 1, MACOS_MODERN), ("Winter is Coming", 1, WINTER_IS_COMING)]

# the contrast a text role needs (WCAG): 4.5:1, but Gordon's Classic keeps Gordon's own softer label colours on slate,
# so it is held to 3:1 (WCAG's floor for large text and controls)
MIN_CONTRAST = {"Gordon's Classic": 3.0}

# every shipped preset: (name, flags, base, roles changed); the extra themes carry their standard after the flags
PRESETS = [("Default", "0:0:0", 0, {}), ("DefaultDark", "1:1:1", 1, {})] + [
    (name, f"1:1:1:{1 - base}", base, changed) for name, base, changed in THEMES]


def palette(base, changed):
    """The roles' colours for one preset."""
    return {role: changed.get(role, pair[base]) for role, pair in ROLES.items()}

# every colour key the app and plugins read, and its role
KEYS = {
    "color_bar_bg": "panel", "color_bar_border": "accent", "color_bar_title_bg": "header",
    "color_bar_title_border": "border_strong", "color_bar_title_stripes": "border",
    "color_bar_title_stripes_dark": "stripe_dark", "color_bar_title_stripes_light": "stripe_light",
    "color_bar_title_symbol": "muted", "color_bar_title_symbol_focus": "text_strong",

    "color_burnchart_fast": "burn_fast", "color_burnchart_mid": "burn_mid", "color_burnchart_slow": "burn_slow",
    "color_burnchart_line": "derived", "color_burnchart_text": "text", "color_burnchart_text_highlight": "text_strong",

    "color_button_bg_dark": "sunken", "color_button_bg_dark_focus": "pressed", "color_button_bg_light": "raised",
    "color_button_bg_light_focus": "raised_hover", "color_button_border": "border_strong",
    "color_button_border_focus": "accent", "color_button_text": "text", "color_button_text_disabled": "disabled",
    "color_button_text_focus": "text_strong", "color_button_update_bg": "update", "color_button_update_text": "on_selection",

    "color_deviation_00": "dev_00", "color_deviation_01": "dev_01", "color_deviation_03": "dev_03",
    "color_deviation_05": "dev_05", "color_deviation_10": "dev_10", "color_deviation_20": "dev_20",

    "color_diagram_area_pmax": "zone_over", "color_diagram_area_pmax15": "zone_15", "color_diagram_area_pmax25": "zone_25",
    "color_diagram_bg": "paper", "color_diagram_bg_diagram": "plot", "color_diagram_bg_graph": "plot",
    "color_diagram_border_dark": "border_strong", "color_diagram_border_light": "border",
    "color_diagram_burn_info": "good", "color_diagram_cursor_bg": "ink_black", "color_diagram_cursor_border": "ink_white",
    "color_diagram_cursor_line": "derived", "color_diagram_default_div": "grid_strong",
    "color_diagram_energy": "energy", "color_diagram_energy_alt": "energy_soft", "color_diagram_factor": "series_cyan",
    "color_diagram_force": "force", "color_diagram_graph_highlight": "highlight",
    "color_diagram_graph_legend_text": "muted", "color_diagram_graph_part1": "series_red",
    "color_diagram_graph_part2": "series_green", "color_diagram_graph_part3": "series_blue",
    "color_diagram_graph_phys": "derived", "color_diagram_graph_point": "text_strong",
    "color_diagram_graph_point_line": "accent", "color_diagram_graph_real": "series_purple",
    "color_diagram_graph_tcc": "series_cyan", "color_diagram_graph_tch": "series_pink",
    "color_diagram_highlight": "highlight", "color_diagram_ladder_bg": "plot", "color_diagram_ladder_border": "border",
    "color_diagram_ladder_sel_bg": "selection", "color_diagram_ladder_sel_text": "on_selection",
    "color_diagram_ladder_text": "text", "color_diagram_light_div": "grid", "color_diagram_mousetip_bg": "tip",
    "color_diagram_mousetip_border": "border_strong", "color_diagram_mousetip_text": "text",
    "color_diagram_pressure": "pressure", "color_diagram_pressure_alt": "pressure_soft",
    "color_diagram_pressure_div": "grid_strong", "color_diagram_pressure_info": "band_text",
    "color_diagram_pressure_loss": "series_pink", "color_diagram_range": "time", "color_diagram_range_div": "border_strong",
    "color_diagram_text": "text", "color_diagram_text_bg": "header", "color_diagram_text_error": "error",
    "color_diagram_text_highlight": "text_strong", "color_diagram_text_inactive": "muted",
    "color_diagram_text_warning": "warning", "color_diagram_velocity": "velocity",
    "color_diagram_velocity_alt": "velocity_soft",

    "color_doku_bg": "paper", "color_doku_block_bg": "block", "color_doku_block_border": "border",
    "color_doku_block_text": "text", "color_doku_border": "border",
    "color_doku_code_comment": "code_comment", "color_doku_code_directive": "code_keyword",
    "color_doku_code_float": "code_float", "color_doku_code_heading": "text_strong",
    "color_doku_code_number": "code_number", "color_doku_code_parenthesis": "code_paren",
    "color_doku_code_pragma": "code_pragma", "color_doku_code_string": "code_string",
    "color_doku_code_symbol": "code_symbol", "color_doku_code_text": "text", "color_doku_code_url": "link",
    "color_doku_linkextern": "link", "color_doku_linkinvalid": "error", "color_doku_linkpage": "link",
    "color_doku_listindex": "link", "color_doku_notetext": "link", "color_doku_quote": "quote",
    "color_doku_search_highlight": "highlight", "color_doku_selection_bg": "selection",
    "color_doku_selection_text": "on_selection", "color_doku_separator": "border",
    "color_doku_source_comment": "code_comment", "color_doku_source_directive": "code_keyword",
    "color_doku_source_number": "code_number", "color_doku_source_parenthesis": "code_paren",
    "color_doku_source_string": "code_string", "color_doku_source_symbol": "code_symbol",
    "color_doku_table_border": "border", "color_doku_table_heading_bg": "header",
    "color_doku_table_heading_text": "text", "color_doku_table_text": "text", "color_doku_text": "text",
    "color_doku_text_disabled": "disabled", "color_doku_text_highlight": "text_strong",
    "color_doku_title_text": "text_strong",

    "color_drawing_bg": "plot", "color_drawing_border": "border", "color_drawing_case": "brass",
    "color_drawing_case_shot": "case_shot", "color_drawing_centerline": "derived",
    "color_drawing_chamber_bolt": "border_strong", "color_drawing_chamber_edge": "ink_black",
    "color_drawing_chamber_line": "chamber_line", "color_drawing_chamber_stock": "stock",
    "color_drawing_dimensions": "dim", "color_drawing_highlight": "highlight", "color_drawing_line": "derived",
    "color_drawing_projectile": "copper", "color_drawing_selected": "pick", "color_drawing_shape_area": "shape",
    "color_drawing_table_bg": "paper", "color_drawing_table_border": "border_strong", "color_drawing_text": "text",
    "color_drawing_text_highlight": "link", "color_drawing_text_label": "muted", "color_drawing_text_value": "text",

    "color_editor_ac_bg": "autocomplete", "color_editor_ac_prev": "muted", "color_editor_ac_prev_highlight": "link",
    "color_editor_ac_text": "text", "color_editor_bg": "input", "color_editor_border": "border",
    "color_editor_dark": "border_strong", "color_editor_folding": "muted", "color_editor_folding_bg": "input",
    "color_editor_folding_highlight": "text_strong", "color_editor_folding_sel": "changed",
    "color_editor_info_bg": "note", "color_editor_info_border": "note_border", "color_editor_info_text": "text",
    "color_editor_light": "border", "color_editor_parenthesis_match_bg": "sel_focus",
    "color_editor_parenthesis_match_text": "text_strong", "color_editor_sb_bg": "panel",
    "color_editor_sb_highlight": "accent", "color_editor_sb_text": "muted", "color_editor_sel": "sel_focus",
    "color_editor_struct": "muted", "color_editor_struct_bg": "block", "color_editor_struct_highlight": "text_strong",
    "color_editor_struct_sel": "error", "color_editor_text": "text",

    "color_gallery_bg": "panel", "color_gallery_border": "border", "color_gallery_highlight": "highlight",
    "color_gallery_selected": "selection", "color_gallery_text": "text", "color_gallery_thumbnail_bg": "thumbnail",
    "color_gallery_thumbnail_border": "border_strong", "color_gallery_thumbnail_text": "text",

    "color_icon_disabled": "disabled", "color_icon_focus": "highlight", "color_icon_hover": "icon_hover",
    "color_icon_hover_fade": "icon_hover_fade", "color_icon_normal": "icon", "color_icon_normal_fade": "icon_fade",

    "color_inspector_bg": "tip", "color_inspector_border": "border_strong", "color_inspector_border_highlight": "accent",
    "color_inspector_border_light": "border", "color_inspector_progress_bg": "selection",
    "color_inspector_progress_text": "on_selection", "color_inspector_text": "text",

    "color_listbox_bg": "list", "color_listbox_bg_alt": "list_alt", "color_listbox_bg_disabled": "list_alt",
    "color_listbox_border": "border", "color_listbox_border_dark": "border_strong", "color_listbox_disclosure": "muted",
    "color_listbox_disclosure_active": "text_strong", "color_listbox_folder1_bg": "stats",
    "color_listbox_folder1_bg_alt": "stats_alt", "color_listbox_folder1_text": "text", "color_listbox_folder_bg": "group",
    "color_listbox_folder_bg_alt": "group_alt", "color_listbox_folder_text": "text", "color_listbox_gridlines": "grid",
    "color_listbox_highlight_bg": "sel_idle", "color_listbox_highlight_border": "border_strong",
    "color_listbox_highlight_text": "text", "color_listbox_rubberband": "rubber",
    "color_listbox_rubberband_border": "notify", "color_listbox_selected_alt_bg": "mark",
    "color_listbox_selected_alt_border": "border_strong", "color_listbox_selected_alt_text": "text",
    "color_listbox_selected_bg": "sel_idle", "color_listbox_selected_border": "border_strong",
    "color_listbox_selected_focus": "sel_focus", "color_listbox_selected_text": "text", "color_listbox_text": "text",
    "color_listbox_text_changed": "changed", "color_listbox_text_cue": "disabled", "color_listbox_text_disabled": "disabled",
    "color_listbox_text_error": "error", "color_listbox_text_important": "link", "color_listbox_title_bg": "header",
    "color_listbox_title_border": "border_strong", "color_listbox_title_text": "text",

    "color_progress_bar_bg": "accent", "color_progress_bar_border": "panel", "color_progress_bg": "border",
    "color_progress_border_lefttop": "border_strong", "color_progress_border_rightbottom": "border_strong",
    "color_progress_textcolor": "text",

    "color_rating_border": "border_strong", "color_rating_high": "rating_high", "color_rating_low": "rating_low",
    "color_rating_mid": "rating_mid",

    "color_scroll_active": "scroll_thumb_hi", "color_scroll_bg": "scroll_track", "color_scroll_bg_active": "scroll_track_hi",
    "color_scroll_bg_selected": "scroll_thumb", "color_scroll_border": "scroll_border",
    "color_scroll_border_active": "scroll_thumb_hi", "color_scroll_border_selected": "border_strong",
    "color_scroll_button": "scroll_button", "color_scroll_button_active": "scroll_button_hi",
    "color_scroll_button_selected": "scroll_thumb", "color_scroll_selected": "scroll_thumb_hi",
    "color_scroll_symbol": "muted", "color_scroll_symbol_active": "text", "color_scroll_symbol_selected": "text_strong",

    "color_separator_dark": "border_strong", "color_separator_light": "border_light",

    "color_shotgroup_bg": "shot_bg", "color_shotgroup_border": "shot_border", "color_shotgroup_darkenimage": "ink_black",
    "color_shotgroup_es": "shot_es", "color_shotgroup_flyer": "shot_out", "color_shotgroup_group": "shot_group",
    "color_shotgroup_group_default": "shot_ok", "color_shotgroup_group_flyer": "shot_flyer",
    "color_shotgroup_group_inactive": "shot_inactive", "color_shotgroup_group_poa": "ink_white",
    "color_shotgroup_group_poa_distance": "shot_soft", "color_shotgroup_group_size": "shot_es",
    "color_shotgroup_group_size_border": "ink_white", "color_shotgroup_group_text": "ink_white",
    "color_shotgroup_highlight": "shot_highlight", "color_shotgroup_linecolor": "shot_line",
    "color_shotgroup_note_bg": "shot_note", "color_shotgroup_note_border": "ink_white",
    "color_shotgroup_note_text": "ink_white", "color_shotgroup_oscillation": "shot_wave",
    "color_shotgroup_poa_default": "shot_poa", "color_shotgroup_sd1": "shot_sd1", "color_shotgroup_sd2": "shot_sd2",
    "color_shotgroup_sd3": "shot_sd3", "color_shotgroup_selected": "shot_selected", "color_shotgroup_text": "shot_text",
    "color_shotgroup_text_bg": "ink_black", "color_shotgroup_text_border": "shot_border",
    "color_shotgroup_title": "ink_white",

    "color_tabpanel_bg": "panel", "color_tabpanel_bg_inactive": "inactive_tab", "color_tabpanel_border": "border",
    "color_tabpanel_border_hover": "border_strong", "color_tabpanel_border_selected": "accent",
    "color_tabpanel_border_selected_project": "accent", "color_tabpanel_btn": "muted",
    "color_tabpanel_btn_inactive": "disabled", "color_tabpanel_btn_mousedown": "error",
    "color_tabpanel_btn_mouseover": "text_strong", "color_tabpanel_project_bg": "project_tab",
    "color_tabpanel_project_bg_inactive": "project_tab_off", "color_tabpanel_project_border_selected": "accent",
    "color_tabpanel_text": "text", "color_tabpanel_text_chg": "changed", "color_tabpanel_text_chg_inactive": "changed_dim",
    "color_tabpanel_text_inactive": "muted",

    "color_window_bg": "window", "color_window_border": "border", "color_window_border_alt": "border_strong",
    "color_window_border_light": "border_light", "color_window_border_notify": "notify", "color_window_edit_bg": "input",
    "color_window_infotext": "error", "color_window_text": "text", "color_window_text_disabled": "disabled",
}

# the property grid's per-value text colours (listbox_type_<name>)
for name in ("a0", "aeff", "b", "ba", "gdepthc", "gtaildiaa", "gtaildiab", "gtailh", "k", "laddercnt", "laddermc", "pc",
             "pcd", "pmethod", "qex", "vb", "xeeff", "xeeff1", "z1", "z2"):
    KEYS["color_listbox_type_" + name] = "text"
for name in ("gdepth", "gmaterial", "gtailtype", "mc", "mp", "xe"):
    KEYS["color_listbox_type_" + name] = "text_strong"
for name in ("caselen", "casevol", "dbul", "dz", "glen", "oal"):
    KEYS["color_listbox_type_" + name] = "geometry"
for name in ("pmaxzul", "ps"):
    KEYS["color_listbox_type_" + name] = "pressure"
for name in ("po", "pt", "sebert"):
    KEYS["color_listbox_type_" + name] = "good"
KEYS["color_listbox_type_gfriction"] = "force"

# text role: the backgrounds it is drawn on
READS_ON = {
    "text": ["window", "panel", "header", "raised", "raised_hover", "sunken", "pressed", "input", "paper", "plot",
             "block", "tip", "note", "list", "list_alt", "group", "group_alt", "stats", "stats_alt", "sel_focus",
             "sel_idle", "mark", "inactive_tab", "project_tab", "project_tab_off", "autocomplete", "burn_fast",
             "burn_mid", "burn_slow", "scroll_track", "scroll_button", "thumbnail"],
    "muted": ["window", "panel", "paper", "plot", "list", "list_alt", "inactive_tab", "block", "input", "tip"],
    "band_text": ["paper", "plot"],
    "error": ["window", "panel", "input", "paper", "list", "list_alt", "block", "inactive_tab"],
    "warning": ["window", "panel", "paper", "plot", "list"],
    "changed": ["panel", "list", "list_alt", "group", "stats", "inactive_tab"],
    "good": ["panel", "paper", "plot", "list", "list_alt"],
    "pressure": ["panel", "paper", "plot", "list", "list_alt"],
    "velocity": ["panel", "paper", "plot", "list"],
    "energy": ["panel", "paper", "plot", "list"],
    "force": ["panel", "paper", "plot", "list"],
    "time": ["panel", "paper", "plot"],
    "link": ["panel", "paper", "plot", "block", "list", "input"],
    "geometry": ["list", "list_alt"],
    "dim": ["plot", "paper"],
    "on_selection": ["selection", "update"],
    "quote": ["paper", "block"],
    **{r: ["list", "list_alt"] for r in ("dev_00", "dev_01", "dev_03", "dev_05", "dev_10", "dev_20")},
    **{r: ["block", "paper"] for r in ("code_comment", "code_keyword", "code_number", "code_float", "code_string",
                                        "code_symbol", "code_paren", "code_pragma")},
    "shot_text": ["shot_bg"],
}

# the words of a colour key, for its label
WORDS = {
    "bg": "background", "alt": "alternate", "sel": "selection", "sb": "sidebar", "ac": "autocomplete",
    "prev": "preview", "btn": "close button", "chg": "changed", "doku": "page", "listbox": "list", "tabpanel": "tab",
    "burnchart": "burn rate chart", "shotgroup": "shot group", "pmax": "over Pmax", "pmax15": "within 15 % of Pmax",
    "pmax25": "within 25 % of Pmax", "div": "lines", "poa": "point of aim", "es": "extreme spread",
    "sd1": "1 SD", "sd2": "2 SD", "sd3": "3 SD", "tcc": "TCC", "tch": "TCH", "dz": "Ø", "linkextern": "web link",
    "linkpage": "page link", "linkinvalid": "broken link", "listindex": "list number", "notetext": "note text",
    "folder": "group", "folder1": "statistics", "mousetip": "mouse tip", "darkenimage": "picture shade",
    "lefttop": "top left", "rightbottom": "bottom right", "infotext": "info text", "struct": "structure",
    "ladder": "ladder", "linecolor": "line", "rubberband": "selection frame", "xeeff1": "xeeff 1",
    "focus": "focused", "mousedown": "pressed", "mouseover": "under the mouse", "hover": "under the mouse",
    "edit": "edit field", "cue": "hint", "fade": "shade",
}


def label(key):
    """A colour key's plain-English label: "color_listbox_bg_alt" -> "list background alternate"."""
    parts = key[len("color_"):].split("_")
    if parts[:2] == ["listbox", "type"]:
        return "list value " + " ".join(parts[2:])
    return " ".join(WORDS.get(w, w) for w in parts)


def luminance(hex_):
    def c(i):
        v = int(hex_[i:i + 2], 16) / 255
        return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4
    return 0.2126 * c(1) + 0.7152 * c(3) + 0.0722 * c(5)


def contrast(a, b):
    la, lb = sorted((luminance(a), luminance(b)), reverse=True)
    return (la + 0.05) / (lb + 0.05)


def problems():
    found = []
    for key, role in KEYS.items():
        if role not in ROLES:
            found.append(f"{key}: no role {role}")
    for name, _, base, changed in PRESETS:
        for role in changed:
            if role not in ROLES:
                found.append(f"{name}: no role {role}")
        roles = palette(base, changed)
        for role, v in roles.items():
            if len(v) != 7 or v[0] != "#" or v != v.lower() or any(ch not in "0123456789abcdef" for ch in v[1:]):
                found.append(f"{name}: {role}: bad colour {v}")
        for text, backs in READS_ON.items():
            for back in backs:
                ratio = contrast(roles[text], roles[back])
                if ratio < MIN_CONTRAST.get(name, 4.5):
                    found.append(f"{name}: {text} {roles[text]} on {back} {roles[back]} is {ratio:.2f}:1")
    return found


def preset(name, flags, base, changed):
    roles = palette(base, changed)
    return f"ColorPreset = {name}:{flags};" + ";".join(f"{k}::{roles[KEYS[k]]}" for k in sorted(KEYS))


def cfg_text():
    return "\n".join(["ColorPresetActive = 1"] + [preset(*p) for p in PRESETS]) + "\n"


def labels_text():
    return "".join(f"{k}={label(k)}\n" for k in sorted(KEYS))


def main():
    found = problems()
    if found:
        print("\n".join(found), file=sys.stderr)
        return 1
    outputs = [(CFG, cfg_text()), (LABELS, labels_text())]
    if "--check" in sys.argv[1:]:
        stale = [p for p, text in outputs if not os.path.exists(p) or open(p, encoding="utf-8").read() != text]
        for p in stale:
            print(f"out of date: {os.path.relpath(p)}", file=sys.stderr)
        return 1 if stale else 0
    for path, text in outputs:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
    print(f"{len(PRESETS)} presets, {len(KEYS)} keys, {len(ROLES)} roles")
    return 0


if __name__ == "__main__":
    sys.exit(main())
