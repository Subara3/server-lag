using UnityEngine;

namespace PingGame
{
    public enum BumpKind
    {
        Wall,
        Obstacle
    }

    /// <summary>ぶつかると転ぶもの（壁、人、箱、机）につける目印。床にはつけない。</summary>
    public class Bumpable : MonoBehaviour
    {
        public BumpKind kind = BumpKind.Obstacle;
    }
}
