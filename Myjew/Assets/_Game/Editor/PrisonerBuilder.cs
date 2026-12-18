using UnityEditor;
using UnityEngine;
using static LightEscape.Editor.LevelBuilder;

namespace LightEscape.Editor
{
    internal static class PrisonerBuilder
    {
        internal static void Build(Transform visual)
        {
            Facet(Shape(visual, PrimitiveType.Capsule, "Prisoner",
                new(0,.68f,0), new(.6f,.68f,.6f)));
            for (int i = 0; i < 3; i++)
                Shape(visual, PrimitiveType.Cylinder, "Stripe",
                    new(0,.4f + .27f * i,0), new(.61f,.055f,.61f));

            Facet(Shape(visual, PrimitiveType.Sphere, "Head",
                new(0,1.53f,.035f), Vector3.one * .52f));
            Facet(Shape(visual, PrimitiveType.Sphere, "Hair",
                new(0,1.56f,.035f), new(.54f,.48f,.54f)), true);

            // 짧은 직선 조각으로 각진 목도리 고리를 만든다.
            var collar = new GameObject("Collar").transform;
            collar.SetParent(visual, false);
            collar.localPosition = Vector3.up * 1.27f;
            const int sides = 12;
            for (int i = 0; i < sides; i++)
            {
                var rotation = Quaternion.Euler(0, 360f * i / sides, 0);
                Shape(collar, PrimitiveType.Cube, "Scarf", rotation * Vector3.forward * .224f,
                    new(.15f,.135f,.095f)).localRotation = rotation;
            }

            var tail = new GameObject("ScarfTail").AddComponent<LineRenderer>();
            tail.transform.SetParent(collar, false);
            tail.transform.localPosition = Vector3.back * .23f;
            tail.sharedMaterial = MaterialFactory.Get("Scarf");
            tail.generateLightingData = true;
            tail.useWorldSpace = true;
            tail.startWidth = .12f;
            tail.endWidth = .085f;
            tail.numCornerVertices = 2;
            tail.positionCount = 0;
        }

        // 기본 도형의 정점을 삼각형마다 분리해 면 단위 법선을 만든다.
        static void Facet(Transform part, bool hemisphere = false)
        {
            var filter = part.GetComponent<MeshFilter>();
            string path = "Assets/_Game/Data/" + part.name + "Faceted.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                var source = filter.sharedMesh;
                var vertices = source.vertices;
                var indices = source.triangles;
                var points = new Vector3[indices.Length];
                for (int i = 0; i < indices.Length; i++)
                {
                    var point = vertices[indices[i]];
                    if (hemisphere) point.y = Mathf.Max(0, point.y);
                    points[i] = point;
                    indices[i] = i;
                }
                mesh = new Mesh { name = part.name, vertices = points, triangles = indices };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, path);
            }
            filter.sharedMesh = mesh;
        }
    }
}
