using NUnit.Framework;
using SquadLegends.Presentation;
using UnityEditor;
using UnityEngine;

namespace SquadLegends.Battle.Tests
{
    /// <summary>
    /// 화면에 그리는 도형의 크기가 전투 판정과 맞는지. 범위 표시는 "지름 1짜리 메시 × 스킬 지름"으로 그리므로,
    /// 메시 크기가 다르면 플레이어가 보는 범위와 실제로 맞는 범위가 어긋난다 (실제 기기에서 겪은 문제).
    /// </summary>
    public sealed class BattleViewMeshTests
    {
        [TestCase("capsuleMesh", PrimitiveType.Capsule)]
        [TestCase("cubeMesh", PrimitiveType.Cube)]
        [TestCase("cylinderMesh", PrimitiveType.Cylinder)]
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
    }
}