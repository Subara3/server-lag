using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace PingGame
{
    /// <summary>
    /// 全体ランキング。ブラウザ版は、ページと同じ場所にある api/ranking.php とやりとりする。
    /// booth.json の rankingUrl があれば、そのアドレスを使う（ゲームとランキングを別の場所に置くとき）。
    /// つながらない場所（サーバーの無い置き場所、Windows版）では何も出さず、ゲームはそのまま遊べる。
    /// 始めたときに合言葉をもらい、終わったときに届けた時刻の一覧と一緒に送る。pingの値と順位はサーバーが決める。
    /// </summary>
    public class OnlineBoard : MonoBehaviour
    {
        [Serializable]
        public class Reply
        {
            public bool ok;
            public string token;
            public string nameKey;
            public int number;
            public int rank;
            public int count;
            public List<RunRecord> top = new List<RunRecord>();
        }

        [Serializable]
        class StartRequest
        {
            public string action = "start";
        }

        [Serializable]
        public class FinishRequest
        {
            public string action = "finish";
            public string token;
            public float[] splits;
            public float duration;
            public int crashes;
        }

        [Serializable]
        class NameRequest
        {
            public string action = "name";
            public string nameKey;
            public string name;
        }

        /// <summary>送った1回分。名前と、サーバーから届く鍵の、どちらが先でもよいように持っておく。</summary>
        class Submission
        {
            public string nameKey = "";
            public string name = "";
        }

        /// <summary>サーバー側の判定（api/ranking.php の TIME_LIMIT）と同じ値。違う長さの回は送らない。</summary>
        public const float RankedTimeLimit = 120f;
        const int TimeoutSeconds = 10;

        /// <summary>全体の上位。読めていなければ空。</summary>
        public List<RunRecord> Top { get; private set; } = new List<RunRecord>();
        /// <summary>直前の回の全体順位（1が1位）。まだ、または送れなかったときは0。</summary>
        public int Rank { get; private set; }
        public int Count { get; private set; }
        /// <summary>直前の回の、全体での通し番号。</summary>
        public int Number { get; private set; }
        /// <summary>送ったが、記録されなかった。</summary>
        public bool Failed { get; private set; }

        /// <summary>いまやりとりしているランキングのアドレス。無ければ空。</summary>
        public string Url => url;

        Game game;
        string url = "";
        // 宛先を替えたあとに、前の宛先からの返事が届いても使わないようにする
        int endpoint;
        string token = "";
        // やり直したあとに前の回の返事が届いても、混ざらないようにする
        int runId;
        Submission submission;
        readonly List<float> splits = new List<float>();

        /// <summary>ページのアドレスから、ランキングのアドレスを作る。http(s) でなければ空文字。</summary>
        public static string UrlFor(string pageUrl)
        {
            string page = ShareLink.BaseOf(pageUrl);
            int host = page.IndexOf("://", StringComparison.Ordinal);
            if (host < 0) return "";
            int slash = page.LastIndexOf('/');
            string folder = slash > host + 2 ? page.Substring(0, slash + 1) : page + "/";
            return folder + "api/ranking.php";
        }

        /// <summary>返事を読む。読めない、または断られたときは null。</summary>
        public static Reply Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                Reply reply = JsonUtility.FromJson<Reply>(json);
                return reply != null && reply.ok ? reply : null;
            }
            catch (ArgumentException)
            {
                // ランキングの無い置き場所では、ページのHTMLなどが返ることがある
                return null;
            }
        }

        public void Setup(Game owner)
        {
            game = owner;
            url = UrlFor(Application.absoluteURL);
            if (url.Length > 0) StartCoroutine(Send(null, Show));
        }

        /// <summary>
        /// ランキングの宛先を替える（booth.json の rankingUrl）。上位を読み直す。前の宛先への問い合わせの返事は捨てる。
        /// 回の途中で替えたときは、その回は全体ランキングに送らない。
        /// </summary>
        public void SetUrl(string address)
        {
            address = BoothConfig.SafeRankingUrl(address);
            if (address.Length == 0 || address == url) return;
            url = address;
            endpoint++;
            token = "";
            submission = null;
            Top = new List<RunRecord>();
            Count = 0;
            Rank = 0;
            Number = 0;
            Failed = false;
            StartCoroutine(Send(null, Show));
        }

        public void BeginRun()
        {
            runId++;
            token = "";
            Rank = 0;
            Number = 0;
            Failed = false;
            submission = null;
            splits.Clear();
            if (url.Length > 0) StartCoroutine(RequestToken(runId));
        }

        public void AddDelivery(float elapsed)
        {
            splits.Add(elapsed);
        }

        public void FinishRun(float duration, int crashes)
        {
            if (token.Length == 0 || splits.Count == 0) return;
            FinishRequest request = new FinishRequest
            {
                token = token,
                splits = splits.ToArray(),
                duration = duration,
                crashes = crashes
            };
            token = "";
            int sent = runId;
            Submission current = submission = new Submission();
            StartCoroutine(Send(JsonUtility.ToJson(request), reply =>
            {
                if (reply != null)
                {
                    Show(reply);
                    current.nameKey = reply.nameKey ?? "";
                    SendName(current);
                }
                if (sent != runId) return;
                Failed = reply == null;
                if (reply == null) return;
                Rank = reply.rank;
                Number = reply.number;
            }));
        }

        /// <summary>
        /// 直前の回に名前を付ける（英大文字と数字、6文字まで。1回だけ）。記録の返事より先に呼んでもよい。
        /// 全体ランキングに送っていない回では何もしない。サーバーに断られたときは、名前なしのまま残る。
        /// </summary>
        public void SubmitName(string playerName)
        {
            if (submission == null || string.IsNullOrEmpty(playerName)) return;
            submission.name = playerName;
            SendName(submission);
        }

        void SendName(Submission target)
        {
            if (target.nameKey.Length == 0 || target.name.Length == 0) return;
            NameRequest request = new NameRequest { nameKey = target.nameKey, name = target.name };
            target.nameKey = "";
            StartCoroutine(Send(JsonUtility.ToJson(request), Show));
        }

        IEnumerator RequestToken(int run)
        {
            // お手本プレイかどうかは StartRun のあとで決まるので、1フレーム待ってから見る
            yield return null;
            if (run != runId || game.IsDemo || !Mathf.Approximately(game.tuning.timeLimit, RankedTimeLimit)) yield break;
            yield return Send(JsonUtility.ToJson(new StartRequest()), reply =>
            {
                if (reply != null && run == runId) token = reply.token ?? "";
            });
        }

        void Show(Reply reply)
        {
            if (reply == null) return;
            Top = reply.top ?? new List<RunRecord>();
            Count = reply.count;
        }

        // body が null なら読むだけ
        IEnumerator Send(string body, Action<Reply> done)
        {
            int sentTo = endpoint;
            using (UnityWebRequest request = body == null ? UnityWebRequest.Get(url) : new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                if (body != null)
                {
                    request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                    request.downloadHandler = new DownloadHandlerBuffer();
                    request.SetRequestHeader("Content-Type", "application/json");
                }
                request.timeout = TimeoutSeconds;
                yield return request.SendWebRequest();
                // 待っている間に宛先が替わっていたら、この返事は古い宛先のもの
                if (sentTo != endpoint) yield break;
                done(request.result == UnityWebRequest.Result.Success ? Parse(request.downloadHandler.text) : null);
            }
        }
    }
}
