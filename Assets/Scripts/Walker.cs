using UnityEngine;

namespace PingGame
{
    /// <summary>決まった場所を往復して歩く人。</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Walker : MonoBehaviour
    {
        public float amplitude = 1.2f;
        public float frequency = 1.3f;

        Rigidbody body;
        Vector3 axis = Vector3.right;
        float phase;
        Vector2 limit = new Vector2(1000f, 1000f);
        Vector3 origin;

        /// <param name="walkAxis">往復する向き</param>
        /// <param name="walkPhase">往復のずれ（ほかの人とそろわないように）</param>
        /// <param name="walkLimit">これより外（x, z）へは出ない</param>
        public void Setup(Vector3 walkAxis, float walkPhase, Vector2 walkLimit)
        {
            axis = walkAxis;
            phase = walkPhase;
            limit = walkLimit;
            Rebase();
        }

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        void OnEnable()
        {
            Rebase();
        }

        // いまいる場所から、飛ばずに歩き出せるように中心を決め直す
        void Rebase()
        {
            origin = transform.position - Offset();
        }

        Vector3 Offset()
        {
            return axis * (Mathf.Sin(Time.time * frequency + phase) * amplitude);
        }

        void FixedUpdate()
        {
            Vector3 position = origin + Offset();
            position.x = Mathf.Clamp(position.x, -limit.x, limit.x);
            position.z = Mathf.Clamp(position.z, -limit.y, limit.y);
            body.MovePosition(position);
        }
    }
}
