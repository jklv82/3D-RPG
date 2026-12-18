using System.IO;
using System.Reflection;
using NUnit.Framework;
using SquadLegends.Battle;
using SquadLegends.Presentation;
using UnityEditor;
using UnityEngine;

namespace SquadLegends.Tests
{
    /// <summary>
    /// 화면에 그리는 도형의 크기가 전투 판정과 맞는지. 범위 표시는 "지름 1짜리 메시·그림 × 스킬 지름"으로 그리므로,
    /// 크기가 다르면 플레이어가 보는 범위와 실제로 맞는 범위가 어긋난다 (실제 기기에서 겪은 문제).
    /// </summary>
    public sealed class BattleViewMeshTests
    {
        [TestCase("capsuleMesh", PrimitiveType.Capsule)]
        [TestCase("cubeMesh", PrimitiveType.Cube)]
        public void DefaultMesh_HasSameSizeAsUnityPrimitive(string field, PrimitiveType type)
        {
            var viewObject = new GameObject("BattleView");
            GameObject primitive = GameObject.CreatePrimitive(type);
            try
            {
                var view = viewObject.AddComponent<BattleView>();
                var mesh = new SerializedObject(view).FindProperty(field).objectReferenceValue as Mesh;

                Assert.That(mesh, Is.Not.Null);
                Assert.That(mesh.bounds.size, Is.EqualTo(primitive.GetComponent<MeshFilter>().sharedMesh.bounds.size));
            }
            finally
            {
                Object.DestroyImmediate(primitive);
                Object.DestroyImmediate(viewObject);
            }
        }

        [Test]
        public void AreaMesh_IsOneMeterSquareOnGround()
        {
            MethodInfo create = typeof(BattleView).GetMethod("CreateAreaMesh", BindingFlags.NonPublic | BindingFlags.Static);
            var mesh = (Mesh)create.Invoke(null, null);
            try
            {
                Assert.That(mesh.bounds.size, Is.EqualTo(new Vector3(1f, 0f, 1f)));
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        /// <summary>범위 그림의 테두리가 판정 경계에 닿아야 하고(안쪽에 있으면 선 밖에서 맞는다), 경계 밖은 비어 있어야 한다.</summary>
        [TestCase("AreaCircle")]
        [TestCase("WarningCircle")]
        [TestCase("WarningFill")]
        public void AreaTexture_ReachesExactlyTheHitRadius(string name)
        {
            var texture = new Texture2D(2, 2);
            try
            {
                texture.LoadImage(File.ReadAllBytes($"Assets/Art/Vfx/{name}.png"));
                for (int i = 0; i < 16; i++)
                {
                    float angle = i * Mathf.PI / 8f + 0.2f;
                    Assert.That(AlphaAt(texture, angle, 0.98f), Is.GreaterThan(0.1f), "경계 바로 안쪽");
                    Assert.That(AlphaAt(texture, angle, 1.02f), Is.LessThan(0.01f), "경계 바로 바깥");
                }
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static float AlphaAt(Texture2D texture, float angle, float radius)
        {
            float half = texture.width * 0.5f;
            int x = Mathf.FloorToInt(half + Mathf.Cos(angle) * radius * half);
            int y = Mathf.FloorToInt(half + Mathf.Sin(angle) * radius * half);
            return x < 0 || y < 0 || x >= texture.width || y >= texture.height ? 0f : texture.GetPixel(x, y).a;
        }
    }
}