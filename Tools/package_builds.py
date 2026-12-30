"""Turn the exported builds into the three packages that are handed out.

Run from the project folder after exporting the browser build and the Windows build:

    python Tools/package_builds.py

It adds the licences folder to Builds/WebGL and Builds/Windows, and writes from them:

    Builds/site/server-lag/               the folder to upload to the web site
    Builds/itch/server-lag-itch.zip       the browser build for itch.io (index.html at the top)
    Builds/itch/server-lag-windows.zip    the Windows build

The only difference between the packages is two lines of StreamingAssets/booth.json:
where the QR code on the result card leads, and where the world ranking lives.
"""
import io
import json
import os
import shutil
import sys
import zipfile

# Where the browser build is published. The QR code on the result card leads here.
SITE_URL = "https://subara3.com/freegame/server-lag/"
# Where the world ranking lives: in the api folder next to the game. The copy on itch.io runs
# from another address, so the packages name it in full.
RANKING_URL = SITE_URL + "api/ranking.php"

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BUILDS = os.path.join(ROOT, "Builds")
BOOTH = "StreamingAssets/booth.json"


def files_under(folder):
    for base, _, names in os.walk(folder):
        for name in names:
            full = os.path.join(base, name)
            yield full, os.path.relpath(full, folder).replace("\\", "/")


def booth_with(path, changes):
    config = json.load(io.open(path, encoding="utf-8"))
    config.update(changes)
    return json.dumps(config, indent=2, ensure_ascii=False) + "\n"


def write_zip(target, source, booth_path, changes, prefix=""):
    os.makedirs(os.path.dirname(target), exist_ok=True)
    if os.path.exists(target):
        os.remove(target)
    with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        for full, relative in files_under(source):
            if "_DoNotShip" in relative:
                continue
            if relative == booth_path:
                archive.writestr(prefix + relative, booth_with(full, changes))
            else:
                archive.write(full, prefix + relative)
    return target


def add_licences(build):
    """Put the licence, the credits and the third-party notices next to the game."""
    target = os.path.join(build, "licenses")
    shutil.copytree(os.path.join(ROOT, "ThirdParty"), os.path.join(target, "ThirdParty"), dirs_exist_ok=True)
    for name in ("LICENSE", "CREDITS.md"):
        shutil.copy2(os.path.join(ROOT, name), target)


def main():
    web = os.path.join(BUILDS, "WebGL")
    windows = os.path.join(BUILDS, "Windows")
    if not os.path.isfile(os.path.join(web, "index.html")):
        sys.exit("Builds/WebGL/index.html is missing. Export the browser build first.")

    add_licences(web)
    if os.path.isdir(windows):
        add_licences(windows)

    site = os.path.join(BUILDS, "site", "server-lag")
    if os.path.isdir(site):
        shutil.rmtree(site)
    shutil.copytree(web, site)
    with io.open(os.path.join(site, BOOTH), "w", encoding="utf-8", newline="\n") as out:
        out.write(booth_with(os.path.join(web, BOOTH), {"shareUrl": SITE_URL, "rankingUrl": RANKING_URL}))
    print("site folder:", site)

    print("itch zip:", write_zip(os.path.join(BUILDS, "itch", "server-lag-itch.zip"), web, BOOTH,
                                 {"shareUrl": SITE_URL, "rankingUrl": RANKING_URL}))

    if os.path.isfile(os.path.join(windows, "PingGame.exe")):
        # The Windows build has no page of its own, so its QR code needs the address written down.
        print("windows zip:", write_zip(os.path.join(BUILDS, "itch", "server-lag-windows.zip"), windows,
                                        "PingGame_Data/" + BOOTH, {"shareUrl": SITE_URL}, "ServerLag-Windows/"))
    else:
        print("Builds/Windows/PingGame.exe is missing; skipped the Windows zip.")


if __name__ == "__main__":
    main()
