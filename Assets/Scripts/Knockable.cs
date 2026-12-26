using System;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// ぶつかられると倒れる人。倒れた体がほかの人に当たれば、その人も倒れる。
    /// しばらくすると、その場で起き上がる。
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Knockable : MonoBehaviour
    {
        enum Mode
        {
            Standing,
            Down,
            GettingUp
        }

        public float downDuration = 2.5f;
        public float getUpDuration = 0.4f;
        public float minImpactSpeed = 2f;

        public event Action Knocked;
        public bool IsDown => mode != Mode.Standing;

        Mode mode;
        Rigidbody body;
        float standY;
        float timer;
        Vector3 fromPosition, toPosition;
        Quaternion fromRotation, toRotation;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.mass = 60f;
            body.angularDamping = 1f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            standY = transform.position.y;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (mode != Mode.Standing) return;

            // 倒すのは、動いているプレイヤーか、倒れて飛んできた人だけ
            Rigidbody other = collision.rigidbody;
            if (other == null || other.isKinematic) return;
            if (other.GetComponent<PlayerRunner>() == null && other.GetComponent<Knockable>() == null) return;

            float speed = collision.relativeVelocity.magnitude;
            if (speed < minImpactSpeed) return;

            Vector3 away = transform.position - other.position;
            away.y = 0f;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : transform.forward;
            Knock(away, speed);
        }

        public void Knock(Vector3 away, float speed)
        {
            if (mode != Mode.Standing) return;
            mode = Mode.Down;
            timer = downDuration;

            Walker walker = GetComponent<Walker>();
            if (walker != null) walker.enabled = false;

            body.isKinematic = false;
            body.linearVelocity = away * Mathf.Clamp(speed * 0.7f, 2f, 6f) + Vector3.up * 2.5f;
            body.angularVelocity = Vector3.Cross(Vector3.up, away) * 6f + UnityEngine.Random.insideUnitSphere * 2f;
            Knocked?.Invoke();
        }

        void FixedUpdate()
        {
            if (mode == Mode.Down)
            {
                timer -= Time.fixedDeltaTime;
                if (timer > 0f) return;

                mode = Mode.GettingUp;
                timer = 0f;
                body.isKinematic = true;
                fromPosition = body.position;
                fromRotation = body.rotation;
                toPosition = new Vector3(body.position.x, standY, body.position.z);
                Vector3 forward = Vector3.ProjectOnPlane(body.rotation * Vector3.up, Vector3.up);
                toRotation = forward.sqrMagnitude > 0.01f ? Quaternion.LookRotation(forward) : Quaternion.identity;
            }
            else if (mode == Mode.GettingUp)
            {
                timer += Time.fixedDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, timer / getUpDuration);
                body.MovePosition(Vector3.Lerp(fromPosition, toPosition, t));
                body.MoveRotation(Quaternion.Slerp(fromRotation, toRotation, t));
                if (timer < getUpDuration) return;

                mode = Mode.Standing;
                // 歩く人は、起き上がった場所を新しい中心にして歩き直す
                Walker walker = GetComponent<Walker>();
                if (walker != null) walker.enabled = true;
            }
        }
    }
}
