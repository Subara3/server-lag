"""JetBrains のコード検査（jb inspectcode）をかけ、指摘を種類ごとに数えて、記録してある件数と比べる。

    python Tools/inspect.py            検査して、増えた種類があれば終了コード 1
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
    sarif = os.path.join(tempfile.mkdtemp(prefix="inspect-"), "inspect.sarif")
    command = [os.environ.get("JB", "jb"), "inspectcode", "ping-game.sln", "--output=" + sarif, "--format=Sarif",
               "--severity=SUGGESTION", "--no-build"]
    subprocess.run(command, cwd=ROOT, check=True, stdout=subprocess.DEVNULL)
    return sarif


def count(sarif):
    with io.open(sarif, encoding="utf-8-sig") as f:
        report = json.load(f)
    counts = collections.Counter()
    for run in report["runs"]:
        for result in run.get("results", []):
            counts[result["ruleId"]] += 1
    return dict(sorted(counts.items()))


def main():
    arguments = sys.argv[1:]
    sarif = arguments[arguments.index("--sarif") + 1] if "--sarif" in arguments else run_inspection()
    now = count(sarif)
    total = sum(now.values())
    if "--update" in arguments:
        with io.open(BASELINE, "w", encoding="utf-8", newline="\n") as f:
            json.dump({"total": total, "rules": now}, f, indent=2)
            f.write("\n")
        print("recorded: %d findings in %d kinds" % (total, len(now)))
        return 0
    with io.open(BASELINE, encoding="utf-8") as f:
        before = json.load(f)["rules"]
    worse = False
    for rule in sorted(set(now) | set(before)):
        a, b = before.get(rule, 0), now.get(rule, 0)
        mark = "" if a == b else ("  more" if b > a else "  fewer")
        worse = worse or b > a
        print("%4d -> %4d  %s%s" % (a, b, rule, mark))
    print("total %d -> %d" % (sum(before.values()), total))
    return 1 if worse else 0


if __name__ == "__main__":
    sys.exit(main())
