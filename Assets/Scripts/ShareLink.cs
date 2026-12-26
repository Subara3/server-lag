using System.Globalization;

namespace PingGame
{
    /// <summary>
    /// 「この記録を超えてみて」と渡すリンク。ブラウザ版のアドレスに、届けたpingと秒数を付ける。
    /// サーバーには何も保存しない。リンクそのものが記録を運ぶ。
    /// </summary>
    public static class ShareLink
    {
        public static string Build(string baseUrl, int ping, float seconds)
        {
            string separator = baseUrl.Contains("?") ? "&" : "?";
            return baseUrl + separator + "p=" + ping + "&t=" + seconds.ToString("0.0", CultureInfo.InvariantCulture);
        }

        /// <summary>アドレスから「?」以降と「#」以降を外す。http(s) のアドレスでなければ空文字。</summary>
        public static string BaseOf(string url)
        {
            if (string.IsNullOrEmpty(url)) return "";
            if (!url.StartsWith("http://") && !url.StartsWith("https://")) return "";
            int cut = url.IndexOfAny(new[] { '?', '#' });
            return cut < 0 ? url : url.Substring(0, cut);
        }

        /// <summary>アドレスから挑戦の内容を読む。付いていない、または値がおかしければ false。</summary>
        public static bool TryParse(string url, out int ping, out float seconds)
        {
            ping = 0;
            seconds = 0f;
            if (string.IsNullOrEmpty(url)) return false;
            int query = url.IndexOf('?');
            if (query < 0) return false;
            string rest = url.Substring(query + 1);
            int hash = rest.IndexOf('#');
            if (hash >= 0) rest = rest.Substring(0, hash);

            bool hasPing = false, hasSeconds = false;
            foreach (string pair in rest.Split('&'))
            {
                int equals = pair.IndexOf('=');
                if (equals <= 0) continue;
                string key = pair.Substring(0, equals), value = pair.Substring(equals + 1);
                if (key == "p") hasPing = int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out ping);
                if (key == "t") hasSeconds = float.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out seconds);
            }
            // 人が書き換えられる値なので、ありえる範囲だけ受け取る
            if (!hasPing || !hasSeconds || ping < 1 || ping > 999 || seconds < 0f || seconds > 3600f)
            {
                ping = 0;
                seconds = 0f;
                return false;
            }
            return true;
        }
    }
}
