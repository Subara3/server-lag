# SERVER LAG を人に渡すときの配置の手引き

どのファイルを、どこから取って、どこへ置くかをまとめたもの。2026-12-26 時点のビルドに合わせて書いている。
ブースでの運用（キー操作、`booth.json` の各項目）は `docs/BOOTH.md` にある。

## 全体図

| 渡すもの | 取ってくる場所 | 置く場所 | 置いたあとにできること |
|---|---|---|---|
| ブラウザ版 | `Builds\site\server-lag` フォルダ | サイトの `freegame` フォルダの中（`https://subara3.com/freegame/server-lag/`） | アドレスを渡せばだれでも遊べる。成績カードのQRコードもここを指す |
| Windows版 | `Builds\itch\server-lag-windows.zip`（ブースのPCには `Builds\Windows`） | zipにして GitHub の Releases。ブースのPCにはフォルダごとコピー | ブースで全画面で動かす |
| ブラウザ版の写し | `Builds\itch\server-lag-itch.zip` | itch.io | 自サイトが重いときの控え。itch.io の中で見つけてもらえる |
| ソース一式 | プロジェクトのフォルダ（下の「リポジトリ」の表のとおり） | GitHub の公開リポジトリ | 審査の必須条件を満たす |
| 紹介動画 | 自分で録画（台本は `docs/VIDEO_SCRIPT.md`） | YouTube に公開 | Devpost に貼る |
| 提出 | 上の4つのアドレス | Devpost の提出フォーム | 応募完了 |

順番は、ロリポップ → Windows版のQR設定 → GitHub → 動画 → Devpost がよい。あとの手順が前のアドレスを使うため。

## 1. ブラウザ版をロリポップに置く

### 上げるもの

プロジェクトのフォルダにある `Builds\site\server-lag` を、**フォルダごと**サイトの `freegame` フォルダの中へ上げる（合計 約32MB）。ほかのゲーム（`freegame/paint-snake/` など）と同じ並びになる。

`Builds\site\server-lag` は、書き出したあとに `python Tools/package_builds.py` を実行すると作られる。中身は `Builds\WebGL` と同じで、`booth.json` に QR の飛び先と全体ランキングのアドレスだけ入っている。

```
freegame/server-lag/           ← サイトの freegame フォルダの中に置く
├─ index.html
├─ Build/
│   ├─ WebGL.loader.js
│   ├─ WebGL.framework.js.unityweb
│   ├─ WebGL.data.unityweb       （約18MB）
│   └─ WebGL.wasm.unityweb       （約13.6MB）
├─ StreamingAssets/
│   ├─ booth.json
│   ├─ UnityServicesProjectConfiguration.json
│   └─ ads/
│       └─ README.txt            （看板の画像を置く場所の説明）
└─ licenses/                     （ライセンスと素材の出どころ）
```

- `Build` と `StreamingAssets` のフォルダ名、大文字小文字、ファイル名は変えない。変えると読み込めない。
- `.htaccess` などサーバー側の設定は要らない作りにしてある（圧縮の展開をページ側で行う）。
- ロリポップのブラウザ上のファイル管理で大きいファイルが上がらないときは、FTPソフト（WinSCP や FileZilla）で上げる。

### 置いたあとのアドレス

```
https://subara3.com/freegame/server-lag/
```

- 音を出さずに開きたいとき：`https://subara3.com/freegame/server-lag/?mute=1`
- 成績カードのQRコードの飛び先は、`booth.json` の `shareUrl` に上のアドレスが入っている。
- 全体ランキングは、ゲームと同じフォルダの中の `api/ranking.php`（`https://subara3.com/freegame/server-lag/api/ranking.php`）を使う。`booth.json` の `rankingUrl` に入れてある。
- サーバー側の `freegame/server-lag/api/` フォルダは、ゲームを上げ直すときに消さない（`Builds\site\server-lag` には `api` フォルダが無いので、上書きで上げれば残る。フォルダごと削除してから上げ直すと、ランキングも消える）。

### 上げたあとに確かめること

1. アドレスを開き、題名の画面が出る（読み込みに数秒〜十数秒かかる）。
2. 1回遊んで結果画面まで進み、成績カードが出る。
3. 成績カードのQRコードをスマホで読み、同じページが「CHALLENGE: beat PING …」つきで開く。
4. 結果画面でCキーを押すと、カードの画像がダウンロードされる。

### あとで更新するとき

`Build` フォルダの4ファイルを上書きする（`index.html` と `StreamingAssets` は、変えていなければそのままでよい）。
古い版が出るときは、ブラウザで Ctrl+F5 を押して読み直す。

## 1b. ブラウザ版を itch.io に置くとき

itch.io は写しとして使う。本命は自サイト（Devpost に書くデモのリンクと、QRコードの飛び先）。

`Builds\itch\server-lag-itch.zip` をそのままアップロードする（`index.html` がzipの一番上にある）。中身は自サイト用と同じで、QRコードは自サイトへ飛ぶ。Windows版を置くなら、同じフォルダの `server-lag-windows.zip`（QRコードの飛び先を入れてある）。

- itch.io 側の設定は「HTML」「This file will be played in the browser」。表示サイズは横長（例：1280×720）にし、全画面ボタンを有効にする。
- itch.io で遊んだ人のQRコードも自サイトへ飛ぶので、「この記録に挑戦」は自サイトで効く。
- itch.io から自サイトのランキングへの通信が通るかは未確認。

## 2. Windows版を渡す

### 入れるもの・外すもの

プロジェクトのフォルダにある `Builds\Windows` から、次のものを1つのフォルダ（例：`ServerLag-Windows`）にまとめてzipにする。

| 入れる | 外す |
|---|---|
| `PingGame.exe` | 名前が `_DoNotShip` で終わるフォルダ（あれば。2026-12-26 の書き出しからは取り除いてある） |
| `PingGame_Data` フォルダ | |
| `UnityPlayer.dll` | |
| `UnityCrashHandler64.exe` | |
| `MonoBleedingEdge` フォルダ | |
| `D3D12` フォルダ | |
| `licenses` フォルダ（ライセンスと素材の出どころ） | |

`PingGame.exe` だけを取り出しても動かない。上の7つは必ず同じフォルダに置く。

### QRコードの飛び先を入れる

Windows版は自分のアドレスを知らないので、サイトのアドレスを書かないとQRコードが出ない。
`Builds\itch\server-lag-windows.zip` には、もう書いてある。`Builds\Windows` をそのままブースのPCへコピーするときは、`PingGame_Data\StreamingAssets\booth.json` をメモ帳で開き、`shareUrl` に書く。

```json
{
  "eventName": "",
  "sponsors": [],
  "adImages": [],
  "bannerImages": [],
  "shareUrl": "https://subara3.com/freegame/server-lag/",
  "timeLimit": 0,
  "idleReturnSeconds": 0,
  "volume": 1.0,
  "muteDemo": false
}
```

### 置く場所

- **審査員・一般向け**：GitHub のリポジトリの Releases にzipを添付する（リポジトリ本体には入れない）。
- **ブースのPC**：フォルダごと好きな場所にコピーし、`PingGame.exe` を起動する。

### Windows版が保存するもの

`%USERPROFILE%\AppData\LocalLow\Subara3\Server Lag\` に次のものができる。

- `ranking.json`：当日の順位と通し番号。消すと順位がまっさらになる。
- `cards` フォルダ：1回ごとの成績カード（PNG）。SNSに載せる画像はここから取れる。

### 看板の広告を本物に差し替えるとき

はじめは架空の銘柄の広告が出ている。本物のスポンサーが決まったら、ビルドし直さずに差し替えられる。

1. 画像を用意する。外周の壁用は横8:縦1（例 1024×128）、スクリーン両脇用は横14:縦15（例 560×600）。PNGかJPG、ファイル名は半角英数字。
2. `booth.json` と同じ場所にある `ads` フォルダに画像を入れる（Windows版は `PingGame_Data\StreamingAssets\ads`、ブラウザ版は `StreamingAssets/ads`）。
3. `booth.json` の `adImages`（壁用）と `bannerImages`（両脇用）に、`"ads/wide1.png"` のように書く。
4. ゲームを起動し直す（ブラウザ版はページを読み直す）。

画像が無くても、`sponsors` に名前を書くだけで、その名前の入った看板になる。

## 3. ソースを GitHub の公開リポジトリに置く

規約上、リポジトリは公開で、ライセンスのファイルと、動かすのに必要なソース・素材がすべて入っていることが必要。

| 入れる | 入れない（Unityが作り直す、または個人の設定） |
|---|---|
| `Assets`（`.meta` も全部） | `Library` |
| `Packages` | `Temp` |
| `ProjectSettings` | `Logs` |
| `docs` | `obj` |
| `ThirdParty`（素材のライセンスの写し） | `UserSettings` |
| `Tools`（モデル変換のスクリプト） | `Builds` |
| `README.md` | `*.csproj`、`*.sln` |
| `LICENSE`（**いちばん上の階層に置く**。GitHubが自動で見つける） | |
| `CREDITS.md` | |
| `DEVLOG.md` | |
| `AI_SHOWCASE.md` | |
| `.idea`（JetBrainsのツールを使った証拠として、入れるのが推奨されている） | |

- リポジトリは https://github.com/Subara3/server-lag （公開、2026-12-26 作成）。「入れない」ものは `.gitignore` に書いてある。Windows版の zip は、同じリポジトリの Releases に置いてある（最新は v1.0.4）。
- エージェント用の設定フォルダ（Unity CLI の手引きなどが入っている）は、リポジトリに入れていない。動作には関係しない。
- リポジトリの README の先頭に、ロリポップのアドレス（遊べるリンク）と動画のアドレスを書き足す。

## 4. Devpost に書くもの

| 欄に入れるもの | 中身 |
|---|---|
| リポジトリ | GitHub の公開リポジトリのアドレス |
| 遊べるビルド | ロリポップのアドレス。Windows版は Releases のアドレスを説明文に書く |
| 動画 | https://youtu.be/s5lxyN4QXno （2026-12-27 公開、1分44秒） |
| 説明文（英語） | `README.md` を元にする |
| 作り方の短い説明 | `AI_SHOWCASE.md` を元にする |
| ボーナス賞の文章 | `AI_SHOWCASE.md` と `DEVLOG.md` を元にする |
| 画像（ギャラリー） | `docs/media/` の `cover-3x2.jpg`（表紙用、3:2）、`title.jpg`、`play.jpg`、`ping400.jpg`、`ping999.jpg`（ping 999 と看板）、`spill.jpg`、`result.jpg`、`name-entry.jpg`、`pause.jpg`、`spill.gif`（転ぶ瞬間）。どれもゲームの画面そのもの |

欄の名前と数は、提出フォームを開いて確かめること（フォームそのものはまだ見ていない）。
締切は日本時間 2027-01-13 4:00。

## 5. SNSやブースで広めるとき

- **アドレスだけ渡す**：`https://subara3.com/freegame/server-lag/`
- **「この記録を超えて」と渡す**：成績カードのQRコードか、その中身のアドレス（末尾に `?p=640&t=87.5` のような記録が付く）。開いた人の題名画面に目標として出る。
- **画像を付ける**：ブラウザ版は結果画面でCキー、Windows版は上の `cards` フォルダから。
- アドレスをSNSに貼ると、見出し画像（リンクのプレビュー）が出るようにしてある（2026-12-27）。画像は配布フォルダの `share.jpg` で、`index.html` が `https://subara3.com/freegame/server-lag/share.jpg` を指している。**サイトに新しい配布フォルダを上げるまでは出ない。** 上げたあと、実際のSNSでの見え方は未確認。

## まだ決まっていないこと・確かめていないこと

- スマホでQRコードを読んで開けるか（PCの画面では読み取りを確かめたが、実機では未確認）。
- **スマホのタッチ操作を入れた（2026-12-27、v1.0.5 から）。** 左半分のドラッグで移動、右半分のドラッグで視点、タップで開始、MENU ボタンで設定。縦持ちのときは「横にしてください」と出る。確かめたのは PC の Chrome に作り物のタッチを送る方法までで、**実機のスマホでは未確認**（最後まで読み込めるか、重くないか、指2本で動かせるか、音が出るか）。ダウンロードは約 33 MB。
