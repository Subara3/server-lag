using System;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// 遊びながら変える数値をここに集める。Gameコンポーネントのインスペクターから実行中に変えられる。
    /// 初期値は2D試作（../ping-game-prototype）の数値を 1m ≒ 34px で換算したもの。
    /// </summary>
    [Serializable]
    public class GameTuning
    {
        [Header("ping")]
        public int[] pings = { 20, 60, 100, 150, 200, 300, 400, 500, 640, 800, 999 };

        [Header("1回の長さ")]
        public float timeLimit = 120f;

        [Header("走り")]
        public float moveSpeed = 6.5f;
        [Tooltip("大きいほど、届いた入力にすぐ追いつく")]
        public float moveResponse = 14f;
        public float turnResponse = 12f;

        [Header("飲み物")]
        public float spillOnWall = 12f;
        public float spillOnObstacle = 35f;
        [Tooltip("届けたときに戻る量。0なら、減った分は最後まで引き継ぐ")]
        public float refillOnDelivery;
        [Tooltip("起き上がった直後、こぼれない時間")]
        public float safeAfterTumble = 0.6f;
        [Tooltip("届けた直後、こぼれない時間")]
        public float safeAfterDelivery = 1f;

        [Header("転び方")]
        [Tooltip("これより遅くぶつかったときは転ばない")]
        public float minImpactSpeed = 2f;
        public float tumbleDuration = 1.2f;
        public float getUpDuration = 0.35f;
        public float bounceSpeed = 2.5f;
        public float popSpeed = 2.5f;
        public float spinSpeed = 7f;

        [Header("ぶつかった瞬間の演出")]
        [Tooltip("ぶつかった瞬間の時間の進み方（1で通常）")]
        public float slowMoScale = 0.3f;
        [Tooltip("スローにしている実時間の秒数")]
        public float slowMoDuration = 0.35f;
        [Tooltip("飲み物が空になって終わるときのスローの秒数")]
        public float slowMoOnEnd = 1f;
        [Tooltip("ぶつかったときの画面の揺れ幅（メートル）")]
        public float shakeOnCrash = 0.35f;

        [Header("結果画面")]
        [Tooltip("終わってから結果を出すまでの秒数（最後の転び方を見せる間）")]
        public float resultDelay = 1.2f;
        [Tooltip("跡を記録する間隔（秒）")]
        public float trailInterval = 0.1f;

        [Header("会場")]
        public Vector2 arenaSize = new Vector2(28f, 18f);
        public float deliveryRadius = 1.6f;
        [Tooltip("次の席は、いまの位置からこれ以上離れた席から選ぶ")]
        public float minSeatDistance = 7.5f;

        [Header("障害物")]
        public int obstaclesAtStart = 4;
        public int obstaclesPerLevel = 1;
        public int obstaclesMax = 12;
        [Tooltip("この段階から、追加される障害物の一部が歩く")]
        public int moversFromLevel = 3;
        public float obstacleSpacing = 3.2f;

        [Header("人のワープ（ラグで位置が飛ぶ）")]
        [Tooltip("この段階から人がワープする（5 = ping 300）")]
        public int warpFromLevel = 5;
        [Tooltip("予告の長さ（秒）。実際にはこれにping分が足される")]
        public float warpTelegraph = 0.9f;
        [Tooltip("ワープが始まる段階での、1人が次に飛ぶまでの平均秒数")]
        public float warpIntervalStart = 7f;
        [Tooltip("最後の段階での、1人が次に飛ぶまでの平均秒数")]
        public float warpIntervalEnd = 3.5f;
        public float warpDistanceMin = 2.5f;
        public float warpDistanceMax = 4.5f;

        [Header("確認用")]
        [Tooltip("PageUp / PageDown でpingの段階を変える")]
        public bool debugKeys = true;

        [Header("パケットロス（一瞬、入力が届かなくなる）")]
        [Tooltip("この段階（0始まり）から起きる。6 は ping 400。")]
        public int lossFromLevel = 6;
        [Tooltip("予告から、実際に届かなくなるまでの秒数。")]
        public float lossTelegraph = 1.1f;
        [Tooltip("届かなくなっている秒数。その間は、直前に送った入力が続く。")]
        public float lossDuration = 0.6f;
        [Tooltip("起きる間隔（秒）。始まる段階での値。前後3割ばらつく。")]
        public float lossIntervalStart = 10f;
        [Tooltip("起きる間隔（秒）。最後の段階での値。")]
        public float lossIntervalEnd = 6f;

        [Header("ブース向け")]
        [Tooltip("結果を出したまま操作が無いとき、タイトルへ戻るまでの秒数")]
        public float idleReturnSeconds = 45f;
        [Tooltip("題名画面のまま誰も触らないとき、この秒数で自動のお手本プレイを始める。0なら始めない。")]
        public float demoAfterSeconds = 18f;
        [Tooltip("自動のお手本プレイを見せる長さ（秒）。終わると題名へ戻る。")]
        public float demoSeconds = 40f;
        [Tooltip("題名の画面に出す名前（仮。本人が決める）。空白で2行に分かれる。")]
        public string title = "SERVER LAG";
        [Tooltip("ブラウザ版を置いたアドレス。入れると、結果画面に「この記録に挑戦」のQRコードが出る。空のときは、ブラウザ版では開いているページ自身のアドレスを使い、Windows版では出さない。")]
        public string shareUrl = "";
    }
}
