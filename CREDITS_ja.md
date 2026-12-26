# CREDITS（日本語版）

このリポジトリに入っている、自作でない素材の出どころとライセンス。正本は英語の [CREDITS.md](CREDITS.md)。内容は同じ。

## 効果音：Kenney（CC0）

- 配布元: Kenney（https://kenney.nl）
- ライセンス: Creative Commons Zero（CC0 1.0、https://creativecommons.org/publicdomain/zero/1.0/）。個人・教育・商用で自由に使え、クレジット表記は任意。
- 各パックに同梱されていた License.txt の写しを `ThirdParty/` に置いた。
- ファイルは名前を変えただけで、音は加工していない。

| ファイル（`Assets/Resources/Sfx/`） | 使いどころ | 元のファイル | パック |
|---|---|---|---|
| `crash.ogg` `crash_2.ogg` `crash_3.ogg` | プレイヤーがぶつかったとき | `impactPunch_heavy_000` 〜 `002.ogg` | [Impact Sounds](https://kenney.nl/assets/impact-sounds) |
| `bonk.ogg` `bonk_2.ogg` `bonk_3.ogg` | 人が倒されたとき | `impactPunch_medium_000` 〜 `002.ogg` | [Impact Sounds](https://kenney.nl/assets/impact-sounds) |
| `splash.ogg` `splash_2.ogg` `splash_3.ogg` | 飲み物がこぼれたとき（コップが落ちる音） | `impactGlass_medium_000` 〜 `002.ogg` | [Impact Sounds](https://kenney.nl/assets/impact-sounds) |
| `step.ogg` `step_2.ogg` 〜 `step_5.ogg` | 足音 | `footstep_concrete_000` 〜 `004.ogg` | [Impact Sounds](https://kenney.nl/assets/impact-sounds) |
| `deliver.ogg` | 席に届けたとき | `confirmation_002.ogg` | [Interface Sounds](https://kenney.nl/assets/interface-sounds) |
| `tick.ogg` | 残り10秒からの1秒ごとの音 | `tick_002.ogg` | [Interface Sounds](https://kenney.nl/assets/interface-sounds) |
| `warn.ogg` | 人がワープする予告 | `question_002.ogg` | [Interface Sounds](https://kenney.nl/assets/interface-sounds) |
| `pingup.ogg` `pingup_2.ogg` `pingup_3.ogg` | pingが上がったとき | `phaserDown1` 〜 `3.ogg` | [Digital Audio](https://kenney.nl/assets/digital-audio) |
| `warp.ogg` `warp_2.ogg` `warp_3.ogg` | 人がワープして現れたとき | `phaseJump1` 〜 `3.ogg` | [Digital Audio](https://kenney.nl/assets/digital-audio) |

## フォント：Barlow Condensed（SIL Open Font License 1.1）

- 配布元: Google Fonts のリポジトリ（https://github.com/google/fonts/tree/main/ofl/barlowcondensed ）。作者は Jeremy Tribby（The Barlow Project Authors、https://github.com/jpt/barlow ）。
- ライセンス: SIL Open Font License 1.1。ソフトウェアへの同梱と再配布ができる。フォント単体での販売はできない。全文の写しは `ThirdParty/BarlowCondensed-OFL.txt`。
- ファイルは加工していない。

| ファイル（`Assets/Resources/Fonts/`） | 使いどころ |
|---|---|
| `BarlowCondensed-ExtraBold.ttf` | 画面の見出しと数字（題名、PING、時間、結果、成績カード） |
| `BarlowCondensed-SemiBold.ttf` | 画面の小さい文字（説明、ラベル） |

## 人物の3Dモデルと動き：Quaternius（CC0）

- 作者: Quaternius（https://quaternius.com ）。元のパックは「Ultimate Modular Men Pack」（https://quaternius.com/packs/ultimatemodularcharacters.html ）と「Ultimate Modular Women Pack」（https://quaternius.com/packs/ultimatemodularwomen.html ）。作者のページの表記は「License: CC0」。
- 取得元: Poly Pizza（https://poly.pizza ）。作者の配布フォルダ（Google Drive）は 2026-12-26 時点で「quota exceeded」となり取得できなかったので、同じモデルを Poly Pizza から1体ずつ取得した。
- ライセンス: Creative Commons Zero（CC0 1.0）。Poly Pizza の各モデルのページに「CC0 1.0」「Public Domain (CC0)」と表示されているものだけを使った（同じパックでも、そこで CC-BY 3.0 と表示されている3体は使っていない）。確認の記録は `ThirdParty/Quaternius-Characters-NOTICE.txt`。
- 加工: GLB を Blender 3.5 で FBX に変換した（`Tools/convert_characters.py`）。1体につき4つに分かれていた体のメッシュを1つにまとめ、動きは24個のうち10個だけを `Anims.fbx` に入れて全員で共有している。服と肌の色は、ゲームが実行時に替えている。

| ファイル（`Assets/Resources/Characters/`） | 使いどころ | 取得元のページ |
|---|---|---|
| `Business.fbx` | 飲み物を運ぶ係（プレイヤー） | [Business Man](https://poly.pizza/m/JFrLIKqvCH) |
| `Casual.fbx` | 観客、席の選手 | [Casual Character](https://poly.pizza/m/kZ3DmIoGip) |
| `Hoodie.fbx` | 観客、席の選手 | [Hoodie Character](https://poly.pizza/m/gKLBoRsyKe) |
| `CasualGirl.fbx` | 観客、席の選手 | [Animated Woman](https://poly.pizza/m/qJ2gsTUBHL) |
| `Punk.fbx` | 観客 | [Punk](https://poly.pizza/m/BTALZymknF) |
| `PunkGirl.fbx` | 観客 | [Punk](https://poly.pizza/m/djXoqejw6w) |
| `Beach.fbx` | 観客 | [Beach Character](https://poly.pizza/m/DojKLcO34E) |
| `Worker.fbx` | 観客 | [Worker](https://poly.pizza/m/Yg2bQZO6Hj) |
| `Dress.fbx` | 観客 | [Animated Woman](https://poly.pizza/m/nIItLV9nxS) |
| `Anims.fbx` | 全員の動き（立つ、歩く、走る、手を振る、ほか） | [Casual Character](https://poly.pizza/m/kZ3DmIoGip) に入っていた動き |

## 音楽・ざわめき・歓声（CC0）

2026-12-26 に、それぞれのページでCC0（Creative Commons 0、著作権放棄）と表示されていることを確かめて取得した。確認の記録は `ThirdParty/Music-and-Crowd-NOTICE.txt`。

| ファイル（`Assets/Resources/Music/`） | 使いどころ | 元の作品 | 作者 | 取得元 |
|---|---|---|---|---|
| `play.ogg` | プレイ中の曲 | A Flawless Getaway（ループ版） | vitalezzz | [OpenGameArt](https://opengameart.org/content/a-flawless-getaway) |
| `title.ogg` | 題名画面と結果画面の曲 | Net Infiltration（ループ版） | vitalezzz | [OpenGameArt](https://opengameart.org/content/net-infiltration) |
| `crowd.ogg` | 会場のざわめき（繰り返し） | Large Crowd Getting Seated in a Symphony Hall | timothyd4y | [Freesound](https://freesound.org/s/472608/) |
| `cheer.ogg` `cheer_2.ogg` | 席に届けたときの歓声 | Crowd Cheer II | FoolBoyMedia | [Freesound](https://freesound.org/s/397435/) |
| `cheer_long.ogg` | 全部届けたときの歓声 | Crowd Cheer II | FoolBoyMedia | [Freesound](https://freesound.org/s/397435/) |

加工：曲は無圧縮版（FLAC・WAV）からOgg Vorbisに変換し、`play.ogg` は音量を3dB下げた。ざわめきは1〜31秒の部分を切り出し、終わりと始まりを3秒重ねて継ぎ目のない27秒の繰り返しにし、音量を4dB下げた。歓声は0.4〜6.2秒と8.6〜14.2秒を切り出して前後をフェードさせた（2つ目は3dB上げた）。長い歓声は全体（20秒）で、終わりの6秒をフェードさせた。

Freesoundの2つは、ページで配っている試聴用のMP3（高音質版）から作った（元のファイルの取得にはログインが要るため）。

これらのファイルを消すと、下の「自作の音」に書いた、計算で作る音楽・ざわめき・歓声に自動で切り替わる。

## 観客の反応と水の音：Freesound（CC0）

2026-12-26 に、それぞれのページでCC0（Creative Commons 0）と表示されていることを確かめて取得した。確認の記録は `ThirdParty/Crowd-and-Water-NOTICE.txt`。
どれも、ページで配っている試聴用のMP3（高音質版）から、下の表の秒数を切り出し、始まりと終わりをなめらかにして音量をそろえた（`Tools/cut_crowd.py`）。

| ファイル | 使いどころ | 元の作品（切り出した秒） | 作者 | 取得元 |
|---|---|---|---|---|
| `Crowd/ouch.ogg` `ouch_2` `ouch_3` `ouch_4` | ぶつかったときの「ああー」 | Crowd Ouch.wav（0.9–3.5、6.9–9.7、11.5–13.5、15.3–17.7） | deleted_user_2104797 | [Freesound](https://freesound.org/s/324897/) |
| `Crowd/shock.ogg` | 飲み物を全部こぼしたとき | Crowd shock.wav（0.55–3.45） | deleted_user_2104797 | [Freesound](https://freesound.org/s/324898/) |
| `Crowd/aww.ogg` | 同上 | aww.wav（0–2.0） | phmiller42 | [Freesound](https://freesound.org/s/124996/) |
| `Crowd/ooh.ogg` `ooh_2` 〜 `ooh_5` | 届けたとき・pingが上がったときの「おおー」 | Crowd Ooohs and Ahhhs in Excitement（5.95–8.0、0.05–1.6、2.25–4.2、11.25–13.1、22.05–24.7） | noah0189 | [Freesound](https://freesound.org/s/264499/) |
| `Crowd/ooh_6.ogg` | 同上 | Group Ooh 2（0.3–2.85） | CHallSmith | [Freesound](https://freesound.org/s/870651/) |
| `Crowd/applause.ogg` | 拍手 | cheering and clapping crowd 2（0–6.5） | AlaskaRobotics | [Freesound](https://freesound.org/s/221567/) |
| `Crowd/applause_2.ogg` `applause_3.ogg` | 拍手と歓声 | applause cheer ext medium crowd enthusiastic whistling…（0–5.5、9.5–15.0） | kyles | [Freesound](https://freesound.org/s/455659/) |
| `Crowd/whistle.ogg` `whistle_2.ogg` | 口笛 | hits and whistling sequence.aiff（5.45–8.35、11.25–12.95） | SoundCollectah | [Freesound](https://freesound.org/s/109748/) |
| `Sfx/wet.ogg` | 飲み物が飛び散る水の音 | Big Water Splash | qubodup | [Freesound](https://freesound.org/s/442773/) |
| `Sfx/wet_2.ogg` | 同上 | Splash | swordofkings128 | [Freesound](https://freesound.org/s/398032/) |

（ファイルは `Assets/Resources/` の下。）

## 実況の声：音声合成で作ったもの

実況の66個の台詞（`Assets/Resources/Voice/*.ogg`）は、録音ではなく、このプロジェクトで音声合成にかけて作った。台詞は自作（`Assets/Scripts/Announcer.cs` の `Lines`）。

- 音声合成: Kyutai の **Pocket TTS**（https://github.com/kyutai-labs/pocket-tts ）。使ったモデルは `kyutai/pocket-tts-without-voice-cloning`（https://huggingface.co/kyutai/pocket-tts-without-voice-cloning ）で、モデルのライセンスは **CC BY 4.0**。声の複製（他人の声をまねる機能）は使っていない。
- 声: モデルに付いている声「marius」。もとは Kyutai の Unmute Voice Donation Project に寄付された録音（`kyutai/tts-voices` の `voice-donations/Selfie.wav`）で、配布元の説明に「licensed as CC0」とある（https://huggingface.co/kyutai/tts-voices 、2026-12-26 に確認）。
- 作り方: `Tools/make_voice.py`。台詞ごとに6〜8通り読ませ、文字起こし（faster-whisper の large-v3）で台詞どおりに聞き取れたものの中から、声が大きく間延びしていないものを選び、無音を切って音量をそろえた。
- 表記: モデルが CC BY 4.0 なので、ここと `README.md` に Kyutai の名前を書いている。記録は `ThirdParty/Voice-NOTICE.txt`。モデルそのものと、声のもとになった寄付録音は、このリポジトリに入っていない（入っているのは、生成した音声だけ）。
- モデルの説明にある「Prohibited use」（同意のないなりすまし、だますための利用、違法・有害な内容）を 2026-12-26 に読んだ。この使い方はどれにも当たらない。
- `booth.json` の `"commentary": false` で実況は流れなくなる。`Assets/Resources/Voice/` を消しても、ゲームは実況なしで動く。

## 会場の広告（架空）

会場の看板に出る広告（LAGGER、PACKET LOSS PIZZA、PIGEON NET、HOTEL WI-FI CO.、RUBBERBAND、AFK MATTRESS、DIAL-UP TELECOM、CTRL+Z INSURANCE）は、このゲームのために作った架空の銘柄で、実在の会社・商品とは関係がない。名前・文句・絵は `Assets/Scripts/Ads.cs` のコードで描いており、画像ファイルは使っていない。2026-12-26 にウェブ検索で、同じ業種で同じ名前の会社や商標が出てこないことを確かめた。RUBBERBAND（ゲームの中ではエナジードリンク）には、衣類の分野で失効した米国の登録が2件、商標の一覧サイトに載っていた（出願番号 86954232、75461967。USPTO では確かめていない）。商標の正式な調査ではない。

## そのほかの絵・形

上の人物モデルのほかに、外部の素材は使っていない。会場、客席の観客（遠くの影）、お盆とグラス、選手のヘッドセットは `Assets/Scripts/` のコードがUnity内蔵の形（箱・球・カプセル・円柱）と計算で作った形から組み立て、光り方・飲み物・画面の図形は `Assets/Resources/Shaders/` の自作シェーダーで出している。大型スクリーンの中の文字など会場内の一部の文字は、Unityに内蔵されているフォント（LegacyRuntime.ttf）で描いている。QRコードは `Assets/Scripts/QrCode.cs` が計算して作る（外部のライブラリは使っていない）。人物モデルが読めないときに使う二頭身キャラも、猫とビーチボール（`Assets/Scripts/Mischief.cs`）も、同じくコードで組み立てている。

## 自作の音

### 計算して作り、ファイルにしたもの

次の効果音は、`Tools/make_sfx.py` が波形を計算して作った（外部の音源は使っていない）。置き場所は `Assets/Resources/Sfx/`。

| ファイル | 使いどころ |
|---|---|
| `glitch.ogg` `glitch_2.ogg` `glitch_3.ogg` | pingが上がったときの「ビビビビ」 |
| `stutter.ogg` | パケットロスが始まるとき |
| `zap.ogg` `zap_2.ogg` | 人がワープして現れたとき（Kenneyの音に重ねる） |
| `sparkle.ogg` `sparkle_2.ogg` | 席に届けたとき（Kenneyの音に重ねる） |
| `thump.ogg` | ぶつかったときの低い衝撃音（Kenneyの音に重ねる） |
| `go.ogg` | 回の始まり |
| `fanfare.ogg` | その日の1位になったとき |
| `win.ogg` `lose.ogg` | 結果画面（届けた・1杯も届けられなかった） |
| `key.ogg` `key_2.ogg` `back.ogg` `ok.ogg` | 名前入力のキー、1文字消す、決定 |
| `jump.ogg` | ジャンプ |

### 起動時に計算して作るもの

次の音は音声ファイルを使わず、起動時に波形を計算して作っている。

- 音楽（ドラム、ベース、分散和音、旋律の4つの層）、会場のざわめき、届けたときの歓声：`Assets/Scripts/Music.cs`。いまは上の「音楽・ざわめき・歓声」のファイルが優先され、ファイルを消したときだけこちらが流れる。
- コップが飛ぶ音：`Assets/Scripts/Sfx.cs`。結果画面の音（勝ち・負け）も、上の `win.ogg`・`lose.ogg` を消すとここで計算した旋律に切り替わる。

## エンジンと道具

- SERVER LAG was made with Unity®. Unity is a trademark or registered trademark of Unity Technologies. Copyright © 2005-2026 Unity Technologies. All rights reserved.（Unityの規約が求める表記。`ProjectSettings/`・`Assets/Settings/` の設定と `Packages/manifest.json` のパッケージはUnityのもので、Unityの規約に従う。このリポジトリのMITライセンスが及ぶのは、このプロジェクトのために書いたコード・シェーダー・文書。）
- 「QRコード」は株式会社デンソーウェーブの登録商標。
- コードは JetBrains Rider と JetBrains Air のセッションで動かした AI のコーディングエージェントで書いた。`DEVLOG.md` と `AI_SHOWCASE.md` を参照。
