using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace PingGame
{
    /// <summary>
    /// ブースの担当者が、Unityを開かずに変えられる設定。StreamingAssets/booth.json に書く
    /// （Windows版は PingGame_Data/StreamingAssets、ブラウザ版は StreamingAssets フォルダ）。
    /// 空の値や0は「変えない」の意味。
    /// </summary>
    [Serializable]
    public class BoothConfig
    {
        public const string FileName = "booth.json";
        public const int MaxSponsors = 12, MaxSponsorLength = 32, MaxEventLength = 40;

        /// <summary>大会やブースの名前。題名画面の流れる帯と成績カードに出る。</summary>
        public string eventName = "";
        /// <summary>会場の看板に出す名前。1つ以上あれば、はじめから入っている架空の広告の代わりに、名前入りの看板が順に出る。</summary>
        public string[] sponsors = Array.Empty<string>();
        /// <summary>外周の壁の看板に出す画像（横8:縦1、1024×128 など）。StreamingAssets の中の場所を書く（例 "ads/wide1.png"）。</summary>
        public string[] adImages = Array.Empty<string>();
        /// <summary>スクリーン両脇の看板に出す画像（横14:縦15、560×600 など）。</summary>
        public string[] bannerImages = Array.Empty<string>();
        /// <summary>成績カードのQRコードで開くアドレス（ブラウザ版を置いた場所）。</summary>
        public string shareUrl = "";
        /// <summary>
        /// 全体ランキングのアドレス（https:// で始まるもの）。空なら、ブラウザ版はページと同じ場所の api/ranking.php を使う。
        /// ゲームとランキングを別の場所に置くとき（ゲームは itch.io、ランキングは自分のサーバーなど）に書く。
        /// </summary>
        public string rankingUrl = "";
        /// <summary>1回の制限時間（秒）。30〜120 に丸める（1回は2分まで。全体ランキングも120秒の回だけ受け付ける）。</summary>
        public float timeLimit;
        const float MaxTimeLimit = 120f;
        /// <summary>結果画面のまま放置されたとき、題名へ戻るまでの秒数。</summary>
        public float idleReturnSeconds;
        /// <summary>全体の音量（0〜1）。書かなければ1。</summary>
        public float volume = 1f;
        /// <summary>true にすると、自動のお手本プレイの間は音を出さない（だれも遊んでいないブースを静かにする）。</summary>
        public bool muteDemo;
        /// <summary>false にすると、実況の声を流さない。</summary>
        public bool commentary = true;
        /// <summary>false にすると、順位表に入っても名前を聞かない。</summary>
        public bool nameEntry = true;
        /// <summary>false にすると、お遊びの要素（転んでいる間の一言、猫、ボール）を出さない。</summary>
        public bool mischief = true;
        /// <summary>Windows版で2台目の画面に観客向けの表示を出す。</summary>
        public bool audienceScreen;

        /// <summary>文字列から読む。読めなければ null。値は安全な範囲に整える。</summary>
        public static BoothConfig Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            BoothConfig config;
            try
            {
                config = JsonUtility.FromJson<BoothConfig>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning(FileName + " could not be read: " + e.Message);
                return null;
            }
            if (config == null) return null;

            config.eventName = Clean(config.eventName, MaxEventLength);
            List<string> names = new List<string>();
            if (config.sponsors != null)
            {
                foreach (string raw in config.sponsors)
                {
                    string name = Clean(raw, MaxSponsorLength);
                    if (name.Length > 0 && names.Count < MaxSponsors) names.Add(name);
                }
            }
            config.sponsors = names.ToArray();
            config.adImages = SafeImages(config.adImages);
            config.bannerImages = SafeImages(config.bannerImages);
            config.shareUrl = ShareLink.BaseOf(config.shareUrl ?? "");
            config.rankingUrl = SafeRankingUrl(config.rankingUrl);
            config.timeLimit = config.timeLimit > 0f ? Mathf.Clamp(config.timeLimit, 30f, MaxTimeLimit) : 0f;
            config.idleReturnSeconds = config.idleReturnSeconds > 0f ? Mathf.Clamp(config.idleReturnSeconds, 10f, 600f) : 0f;
            config.volume = Mathf.Clamp01(config.volume);
            return config;
        }

        /// <summary>ランキングのアドレスとして使えるものだけ通す（https:// で始まり、空白や引用符を含まない）。だめなら空文字。</summary>
        public static string SafeRankingUrl(string raw)
        {
            string address = (raw ?? "").Trim();
            if (address.Length < 12 || address.Length > 200) return "";
            if (!address.StartsWith("https://", StringComparison.Ordinal)) return "";
            foreach (char c in address)
            {
                if (c <= ' ' || c > '~' || c == '"' || c == '\'' || c == '<' || c == '>' || c == '\\') return "";
            }
            return address;
        }

        // 画像の名前は、StreamingAssets の中を指す安全なものだけ残す
        static string[] SafeImages(string[] names)
        {
            List<string> safe = new List<string>();
            if (names != null)
            {
                foreach (string raw in names)
                {
                    string name = (raw ?? "").Trim();
                    if (Ads.IsSafeName(name) && safe.Count < MaxSponsors) safe.Add(name);
                }
            }
            return safe.ToArray();
        }

        // 会場の文字は英数字の太字なので、大文字にそろえ、改行やタブは空白にする
        static string Clean(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text)) return "";
            System.Text.StringBuilder result = new System.Text.StringBuilder();
            foreach (char c in text.Trim())
            {
                result.Append(char.IsControl(c) ? ' ' : char.ToUpperInvariant(c));
                if (result.Length >= maxLength) break;
            }
            return result.ToString().Trim();
        }

        /// <summary>
        /// 設定ファイルを読んで done に渡す（無い・読めないときは呼ばない）。
        /// Windows版とエディタでは、この関数を呼んだその場で読み終わる。ブラウザ版は読み込みを待つ。
        /// </summary>
        public static IEnumerator Load(Action<BoothConfig> done)
        {
            string path = Path.Combine(Application.streamingAssetsPath, FileName);
            string json = null;
            if (path.Contains("://"))
            {
                using (UnityWebRequest request = UnityWebRequest.Get(path))
                {
                    yield return request.SendWebRequest();
                    if (request.result == UnityWebRequest.Result.Success) json = request.downloadHandler.text;
                }
            }
            else
            {
                try
                {
                    if (File.Exists(path)) json = File.ReadAllText(path);
                }
                catch (Exception e)
                {
                    Debug.LogWarning(FileName + " could not be read: " + e.Message);
                }
            }
            BoothConfig config = Parse(json);
            if (config != null) done(config);
        }
    }
}
