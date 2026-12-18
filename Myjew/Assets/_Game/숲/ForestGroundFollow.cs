using System.Collections.Generic;
using LightEscape.Enemies;
using UnityEngine;

namespace LightEscape.Core
{
    /// <summary>숲 땅의 굴곡 위로 개와 조련사의 겉모습만 올린다. 위치와 판정(Root)은 건드리지 않는다.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class ForestGroundFollow : MonoBehaviour
    {
        [SerializeField] MeshFilter ground;
        public void Configure(MeshFilter value) => ground = value;

        readonly List<Transform> roots = new(), visuals = new();
        Vector3[] points;
        int rows, columns;

        void Start()
        {
            if (!Prepare()) { enabled = false; return; }
            foreach (var dog in FindObjectsByType<PatrolDog>(FindObjectsSortMode.None)) Add(dog.transform);
            foreach (var handler in FindObjectsByType<DogHandler>(FindObjectsSortMode.None)) Add(handler.transform);
        }

        void Add(Transform root)
        {
            var visual = root.Find("Visual");
            if (!visual) return;
            roots.Add(root);
            visuals.Add(visual);
        }

        bool Prepare()
        {
            if (!ground || !ground.sharedMesh || !ground.sharedMesh.isReadable) return false;
            points = ground.sharedMesh.vertices;
            rows = 1;
            while (rows < points.Length && Mathf.Abs(points[rows].x - points[0].x) < .0001f) rows++;
            columns = points.Length / rows;
            return rows > 1 && columns > 1;
        }

        public float HeightAt(Vector3 world)
        {
            if (points == null && !Prepare()) return 0;
            var p = ground.transform.InverseTransformPoint(world);
            float fx = (p.x - points[0].x) / (points[rows].x - points[0].x);
            if (fx < 0 || fx >= columns - 1 || p.z < points[0].z || p.z >= points[rows - 1].z) return 0;
            int i = (int)fx, low = 0, high = rows - 1;
            while (high - low > 1)
            {
                int middle = (low + high) / 2;
                if (points[middle].z <= p.z) low = middle; else high = middle;
            }
            float tx = fx - i, tz = Mathf.InverseLerp(points[low].z,points[high].z,p.z);
            int a = i * rows, b = a + rows;
            float y = Mathf.Lerp(Mathf.Lerp(points[a + low].y,points[a + high].y,tz),
                Mathf.Lerp(points[b + low].y,points[b + high].y,tz),tx);
            return Mathf.Max(0,ground.transform.TransformPoint(new Vector3(p.x,y,p.z)).y);
        }

        void LateUpdate()
        {
            for (int i = 0; i < roots.Count; i++)
                if (roots[i]) visuals[i].position = roots[i].position + Vector3.up * HeightAt(roots[i].position);
        }
    }
}
