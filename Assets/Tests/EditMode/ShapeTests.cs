using NUnit.Framework;
using UnityEngine;

namespace PingGame.Tests
{
    public class ShapeTests
    {
        // ブラウザ版で CreatePrimitive が使えないので、内蔵の形を名前で取っている。
        // 名前を間違えると別の大きさの形が返るため、標準の形と同じものかを確かめる。
        [Test]
        public void 内蔵の形はUnity標準の形と同じ([Values(PrimitiveType.Cube, PrimitiveType.Sphere, PrimitiveType.Capsule,
                PrimitiveType.Cylinder, PrimitiveType.Quad, PrimitiveType.Plane)]
            PrimitiveType type)
        {
            GameObject reference = GameObject.CreatePrimitive(type);
            Mesh expected = reference.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(reference);

            Mesh actual = Look.PrimitiveMesh(type);
            Assert.IsNotNull(actual);
            Assert.AreEqual(expected.vertexCount, actual.vertexCount);
            Assert.AreEqual(expected.bounds.size, actual.bounds.size);
        }
    }
}
