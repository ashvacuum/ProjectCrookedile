"""Save every part drawn in card.js as a transparent PNG where the game's card reads them: Assets/Art/AI/Card Parts/, and
Card Windows/ for the shapes that cut the picture.

    py tools/card_lab/export_parts.py            every part
    py tools/card_lab/export_parts.py class-faith  only files whose name starts with this

It overwrites the files it saves, so name the ones you want once some of them are painted by hand.
Needs Edge or Chrome, which draws the parts in the background."""
import base64
import pathlib
import re
import subprocess
import sys
import tempfile

HERE = pathlib.Path(__file__).resolve().parent
ART = HERE.parents[1] / "Assets" / "Art" / "AI"
BROWSERS = [
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files\Google\Chrome\Application\chrome.exe",
    "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
]


def main() -> None:
    only = tuple(sys.argv[1:])
    browser = next((b for b in BROWSERS if pathlib.Path(b).exists()), None)
    if browser is None:
        sys.exit("Edge or Chrome is needed to draw the parts.")
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as profile:
        page = subprocess.run(
            [browser, "--headless=new", "--disable-gpu", "--disable-sync", "--disable-extensions", "--no-first-run", f"--user-data-dir={profile}", "--virtual-time-budget=60000",
             "--dump-dom", (HERE / "export.html").as_uri()],
            capture_output=True, timeout=180,
        ).stdout.decode("utf-8", "replace").replace("\r\n", "\n")
    found = re.search(r"PARTS\n(.*)\nEND", page, re.S)
    if not found:
        sys.exit("The browser did not finish drawing the parts.")
    saved = 0
    for line in found.group(1).splitlines():
        name, data = line.split(" ", 1)
        if not only or name.startswith(only):
            folder = ART / ("Card Windows" if name.startswith("window-") else "Card Parts")
            folder.mkdir(parents=True, exist_ok=True)
            (folder / f"{name}.png").write_bytes(base64.b64decode(data))
            saved += 1
    print(f"Saved {saved} parts under {ART}")


if __name__ == "__main__":
    main()
