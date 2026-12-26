using System.Collections.Generic;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// 結果画面で、走った跡を床に描く。
    /// 青い太い帯が「入力どおりならいたはずの場所」、白い細い線が「実際に体がいた場所」、赤い×がぶつかった場所。
    /// 2本のずれが、そのままラグの大きさになる。
    /// </summary>
    public class ReplayView : MonoBehaviour
    {
        [Tooltip("跡を描ききるまでの秒数")]
        public float drawSeconds = 4f;
        [Tooltip("描き終わってから、もう一度描き直すまでの秒数")]
        public float holdSeconds = 3f;

        Ribbon input, actual;
        readonly List<GameObject> marks = new List<GameObject>();
        readonly List<int> markSamples = new List<int>();
        int sampleCount;
        float clock;

        void Awake()
        {
            input = new Ribbon("Input Trail", transform, GrayBox.Drink, 0.36f, 0.05f);
            actual = new Ribbon("Actual Trail", transform, GrayBox.Light, 0.14f, 0.09f);
            gameObject.SetActive(false);
        }

        /// <param name="actualTrail">実際の位置（一定間隔で記録したもの）</param>
        /// <param name="inputTrail">同じ時刻の、入力どおりならいたはずの位置</param>
        /// <param name="crashes">ぶつかった位置</param>
        /// <param name="crashSamples">ぶつかったのが何番目の記録のときか</param>
        public void Show(List<Vector3> actualTrail, List<Vector3> inputTrail, List<Vector3> crashes, List<int> crashSamples)
        {
            Clear();
            sampleCount = actualTrail.Count;
            input.Build(inputTrail);
            actual.Build(actualTrail);

            for (int i = 0; i < crashes.Count; i++)
            {
                GameObject mark = new GameObject("Crash");
                mark.transform.SetParent(transform, false);
                mark.transform.position = new Vector3(crashes[i].x, 0.13f, crashes[i].z);
                GrayBox.Box("A", mark.transform, Vector3.zero, new Vector3(1.3f, 0.04f, 0.22f), Look.Glow(GrayBox.Crash, 1.7f), false)
                    .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                GrayBox.Box("B", mark.transform, Vector3.zero, new Vector3(1.3f, 0.04f, 0.22f), Look.Glow(GrayBox.Crash, 1.7f), false)
                    .transform.localRotation = Quaternion.Euler(0f, -45f, 0f);
                mark.SetActive(false);
                marks.Add(mark);
                markSamples.Add(crashSamples[i]);
            }

            clock = 0f;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            Clear();
            gameObject.SetActive(false);
        }

        void Clear()
        {
            foreach (GameObject mark in marks) Destroy(mark);
            marks.Clear();
            markSamples.Clear();
        }

        void Update()
        {
            clock += Time.unscaledDeltaTime;
            if (clock > drawSeconds + holdSeconds) clock = 0f;

            int shown = Mathf.RoundToInt(Mathf.Clamp01(clock / drawSeconds) * sampleCount);
            input.Reveal(shown);
            actual.Reveal(shown);
            for (int i = 0; i < marks.Count; i++) marks[i].SetActive(markSamples[i] <= shown);
        }

        /// <summary>点の列を、床に寝かせた帯のメッシュにする。先頭から何区間ぶんだけ見せるかを変えられる。</summary>
        class Ribbon
        {
            readonly Mesh mesh;
            readonly float width, y;
            int[] triangles = System.Array.Empty<int>();
            int segments;

            public Ribbon(string name, Transform parent, Color color, float ribbonWidth, float height)
            {
                width = ribbonWidth;
                y = height;
                mesh = new Mesh { name = name };
                GameObject go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer renderer = go.AddComponent<MeshRenderer>();
                // 暗い床の上でもはっきり見えるよう、自分で光る線にする
                renderer.sharedMaterial = Look.Glow(color, 1.25f);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            public void Build(List<Vector3> points)
            {
                segments = Mathf.Max(0, points.Count - 1);
                Vector3[] vertices = new Vector3[segments * 4];
                Vector3[] normals = new Vector3[segments * 4];
                triangles = new int[segments * 6];

                for (int i = 0; i < segments; i++)
                {
                    Vector3 a = new Vector3(points[i].x, y, points[i].z);
                    Vector3 b = new Vector3(points[i + 1].x, y, points[i + 1].z);
                    Vector3 along = b - a;
                    // ほとんど動いていない区間も点として見えるよう、最低限の長さを持たせる
                    along = along.sqrMagnitude > 0.0001f ? along.normalized : Vector3.forward;
                    Vector3 side = Vector3.Cross(Vector3.up, along) * (width * 0.5f);
                    Vector3 cap = along * (width * 0.5f);

                    int v = i * 4;
                    vertices[v] = a - cap - side;
                    vertices[v + 1] = a - cap + side;
                    vertices[v + 2] = b + cap - side;
                    vertices[v + 3] = b + cap + side;
                    for (int n = 0; n < 4; n++) normals[v + n] = Vector3.up;

                    int t = i * 6;
                    triangles[t] = v;
                    triangles[t + 1] = v + 2;
                    triangles[t + 2] = v + 1;
                    triangles[t + 3] = v + 1;
                    triangles[t + 4] = v + 2;
                    triangles[t + 5] = v + 3;
                }

                mesh.Clear();
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices = vertices;
                mesh.normals = normals;
                mesh.SetTriangles(triangles, 0, 0, 0);
                mesh.bounds = new Bounds(Vector3.zero, new Vector3(200f, 10f, 200f));
            }

            public void Reveal(int sampleCount)
            {
                int count = Mathf.Clamp(sampleCount - 1, 0, segments);
                mesh.SetTriangles(triangles, 0, count * 6, 0, false);
            }
        }
    }
}
