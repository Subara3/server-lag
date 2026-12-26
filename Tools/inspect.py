"""JetBrains のコード検査（jb inspectcode）をかけ、指摘を種類ごと・場所ごとに数えて、記録してあるものと比べる。

    python Tools/inspect.py            検査して、増えた種類か、記録に無い指摘があれば終了コード 1
    python Tools/inspect.py --update   検査して、いまの件数を記録し直す
    python Tools/inspect.py --sarif F  すでにある検査結果 F を数えるだけ

前もって: Unity か Rider でプロジェクトを一度開いて ping-game.sln を作っておく。
jb は `dotnet tool install -g JetBrains.ReSharper.GlobalTools` で入る。別の場所に入れたときは環境変数 JB に実行ファイルの場所を書く。
"""
import collections
import io
import json
import os
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BASELINE = os.path.join(ROOT, "Tools", "inspection-baseline.json")


def run_inspection():
    work = tempfile.mkdtemp(prefix="inspect-")
    sarif = os.path.join(work, "inspect.sarif")
    # 設定（.editorconfig や DotSettings）を変えたあと、前のキャッシュが古い指摘を返したことがある。
    # 毎回新しいキャッシュで検査する。遅くなるが、結果が設定と必ず合う。
    command = [os.environ.get("JB", "jb"), "inspectcode", "ping-game.sln", "--output=" + sarif, "--format=Sarif",
               "--severity=SUGGESTION", "--no-build", "--caches-home=" + os.path.join(work, "caches")]
    subprocess.run(command, cwd=ROOT, check=True, stdout=subprocess.DEVNULL)
    return sarif


def count(sarif):
    """種類ごとの件数と、指摘ひとつずつ（種類・ファイル・文面）の件数を返す。

    行番号は入れない。上に1行足しただけで変わってしまうから。文面には、指摘された名前が入っている。
    """
    with io.open(sarif, encoding="utf-8-sig") as f:
        report = json.load(f)
    counts = collections.Counter()
    places = collections.Counter()
    for run in report["runs"]:
        for result in run.get("results", []):
            counts[result["ruleId"]] += 1
            locations = result.get("locations") or [{}]
            uri = locations[0].get("physicalLocation", {}).get("artifactLocation", {}).get("uri", "?")
            places["%s | %s | %s" % (result["ruleId"], uri, result.get("message", {}).get("text", ""))] += 1
    return dict(sorted(counts.items())), dict(sorted(places.items()))


def main():
    arguments = sys.argv[1:]
    sarif = arguments[arguments.index("--sarif") + 1] if "--sarif" in arguments else run_inspection()
    now, places = count(sarif)
    total = sum(now.values())
    if "--update" in arguments:
        with io.open(BASELINE, "w", encoding="utf-8", newline="\n") as f:
            json.dump({"total": total, "rules": now, "findings": places}, f, indent=2, ensure_ascii=False)
            f.write("\n")
        print("recorded: %d findings in %d kinds" % (total, len(now)))
        return 0
    with io.open(BASELINE, encoding="utf-8") as f:
        recorded = json.load(f)
    before = recorded["rules"]
    worse = False
    # 件数が同じでも、直した指摘の代わりに別の指摘が入っていることがある。ひとつずつ比べる
    known = recorded.get("findings", {})
    for place in sorted(places):
        if places[place] > known.get(place, 0):
            worse = True
            print("new: " + place)
    for place in sorted(known):
        if known[place] > places.get(place, 0):
            print("gone: " + place)
    for rule in sorted(set(now) | set(before)):
        a, b = before.get(rule, 0), now.get(rule, 0)
        mark = "" if a == b else ("  more" if b > a else "  fewer")
        worse = worse or b > a
        print("%4d -> %4d  %s%s" % (a, b, rule, mark))
    print("total %d -> %d" % (sum(before.values()), total))
    return 1 if worse else 0


if __name__ == "__main__":
    sys.exit(main())
