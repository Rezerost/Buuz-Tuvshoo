# Buuz-Tuvshoo

**English** | [Монгол](README.mn.md)

A Mongolian **phonetic Cyrillic** keyboard for Windows 10/11, inspired by the old [Buuz](https://code.google.com/archive/p/buuz/) IME.

Buuz is a 2012 legacy IME. On current Windows its composition window often doesn't show, so you type blind until you press space. This project does the same job with a normal keyboard layout plus a small tray helper, so every letter shows as you type.

> **Status: experimental.** Built for personal use and shared as is. Please open an issue if something types wrong.

## Install

1. Download the latest zip from [Releases](../../releases) and extract it.
2. Open PowerShell in that folder and run:

   ```powershell
   powershell -ExecutionPolicy Bypass -File install.ps1
   ```

   Windows asks for administrator approval once, to register the layout.
3. Sign out and back in, then press **Win+Space** and pick **Mongolian Phonetic (Buuz-style)**.

Remove it with `uninstall.ps1`.

## How to type

| Keys | Result |
|---|---|
| A B V G D Z K L M N O P R S T U F C | а б в г д з к л м н о п р с т у ф ц |
| H or X | х |
| J | ж |
| E | э |
| Q / W | ө / ү |
| Y | ы |
| S then H | с → **ш** |
| C then H | ц → **ч** |
| Y then E / O / U / A | ы → **е / ё / ю / я** |
| I | и |
| I after а о у э ө ү ы | **й** (ай, ой, уй, эй, өй, үй, ый) |
| I, I | **ий** |
| I, I, I | **ы** |
| `[` `]` `\` `` ` `` `'` | ч щ ъ ё ь |
| AltGr + E / A / U / I / Y | е я ю й ь |
| AltGr + T | ₮ |
| AltGr + `[` `]` `\` `'` | the usual `[` `]` `\` `'` |

AltGr + I gives the opposite of plain I (a plain и after a vowel, or й elsewhere).

Shifted keys give capitals. `, . ; /` and the digits are unchanged.

## How it works

- **Layout** (`layout/BuuzPh.klc`, built into `dist/*/BuuzPh.dll`): a standard Windows layout, so letters appear immediately.
- **Helper** (`helper/BuuzHelper.cs`, built into `dist/BuuzHelper.exe`): a tray app with a low-level keyboard hook. It only acts while this layout is active. It keeps a few flags in memory (the last letter typed) to do the swaps above, and it does not log, store or send anything over the network.

Without the helper the layout still works, but S then H gives `сх`.

## Known limits

- The helper doesn't work in windows running as administrator.
- Swaps (с → ш) delete and retype the last letter, so a few apps may flicker.
- Which spelling takes **ий** or **ы** in a suffix (vowel harmony) is not decided automatically.
- The helper is unsigned, so antivirus may warn about it. The source is in this repo and you can build it yourself.

## Build from source

The layout is compiled with `kbdutool.exe` from Microsoft's [Keyboard Layout Creator 1.4](https://www.microsoft.com/en-us/download/details.aspx?id=22339) (`kbdutool -u -m BuuzPh.klc` for x64, `kbdutool -u BuuzPh.klc` for x86). The helper builds with the compiler that ships with Windows:

```powershell
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /target:winexe /platform:x64 /out:BuuzHelper.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll helper\BuuzHelper.cs
```

## Credits

Typing scheme inspired by Buuz by Odbayar Nyamtseren (Apache License 2.0). No Buuz code is used here, and this project is not affiliated with it.

## License

MIT, see [LICENSE](LICENSE).
