using System.Collections.Generic;
using UnityEngine;

namespace Lab40
{
    public sealed class BenchWiring : MonoBehaviour
    {
        [SerializeField] private Material cableMaterial;
        [SerializeField] private GameObject plugPrefab;
        [SerializeField] private float tableHeight = 0.765f;
        [SerializeField] private float rackFrontZ = -0.135f;
        [SerializeField] private float standFrontZ = -0.175f;
        private sealed class Cord
        {
            public BenchControl a, b;
            public GameObject model;
            public Mesh mesh;
        }

        private readonly List<Cord> cords = new List<Cord>();
        private readonly List<Lead> electrical = new List<Lead>();
        private static readonly Color[] Colors = {
            new Color(0.82f, 0.15f, 0.11f), new Color(0.15f, 0.36f, 0.73f),
            new Color(0.17f, 0.18f, 0.20f), new Color(0.94f, 0.67f, 0.14f),
            new Color(0.16f, 0.58f, 0.40f), new Color(0.60f, 0.29f, 0.56f)
        };

        private int colorIndex;
        public BenchControl Selected { get; private set; }
        public IList<Lead> Electrical => electrical;
        public void Cancel() { Selected = null; }

        public BenchControl ConnectedSocket(BenchControl socket)
        {
            foreach (Cord cord in cords)
            {
                if (cord.a == socket) return cord.b;
                if (cord.b == socket) return cord.a;
            }
            return null;
        }

        public void Clear()
        {
            Cancel();
            foreach (Cord cord in cords) ReleaseCord(cord);
            cords.Clear();
            electrical.Clear();
            colorIndex = 0;
        }

        private void OnDestroy() => Clear();

        private static void ReleaseCord(Cord cord)
        {
            if (cord.model != null)
            {
                cord.model.SetActive(false);
                Destroy(cord.model);
            }
            Destroy(cord.mesh);
        }

        public void Select(BenchControl socket)
        {
            if (Selected == null) { Selected = socket; return; }
            BenchControl first = Selected;
            Selected = null;
            if (first.node == socket.node) return;
            for (int i = 0; i < cords.Count; ++i)
            {
                Cord cord = cords[i];
                if ((cord.a == first && cord.b == socket) || (cord.b == first && cord.a == socket))
                {
                    ReleaseCord(cord);
                    cords.RemoveAt(i);
                    electrical.RemoveAt(i);
                    return;
                }
            }
            // Occupancy is per physical jack. Parallel jacks can share an electrical node.
            if (ConnectedSocket(first) != null || ConnectedSocket(socket) != null) return;
            int lane = colorIndex++ % Colors.Length;
            Cord link = Draw(first, socket, Colors[lane], lane);
            cords.Add(link);
            electrical.Add(new Lead(first.node, socket.node));
        }

        // Route flexible leads onto the table in front of each device.
        // A lead on the sloping plate first follows its face towards the front edge.
        private Vector3[] ExitPath(BenchControl s, Vector3 neck, int lane, float lateral)
        {
            Vector3 normal = s.Outward;
            bool rack = normal.y < 0.45f;
            float edge = rack ? rackFrontZ : standFrontZ;
            Vector3 bend = neck + normal * 0.020f;
            Vector3 edgePoint = rack ? bend : bend - s.transform.up *
                Mathf.Max(0.01f, (bend.z - edge) / Mathf.Max(0.1f, s.transform.up.z));
            if (!rack) edgePoint.x += (lane - 2.5f) * 0.006f;
            edgePoint.y = Mathf.Max(edgePoint.y, tableHeight + 0.018f);
            float z = Mathf.Min(edgePoint.z - 0.037f - lane * 0.008f, edge - 0.046f);
            Vector3 lower = new Vector3(edgePoint.x + lateral, tableHeight + 0.005f + 0.0007f * lane, z);
            return new[] { neck, bend, edgePoint, lower };
        }

        private Cord Draw(BenchControl a, BenchControl b, Color color, int lane)
        {
            var wire = new GameObject(a.name + " ↔ " + b.name);
            wire.transform.SetParent(transform, false);
            var props = new MaterialPropertyBlock();
            props.SetColor("_Color", color);
            Vector3 neckA = InstallPlug(a, wire.transform, props);
            Vector3 neckB = InstallPlug(b, wire.transform, props);
            float dx = neckB.x - neckA.x;
            float spread = Mathf.Max(0f, (0.036f - Mathf.Abs(dx)) * 0.5f) * (dx < 0f ? -1f : 1f);
            var left = ExitPath(a, neckA, lane, -spread);
            var right = ExitPath(b, neckB, lane, spread);
            Vector3 mid = (left[3] + right[3]) * 0.5f;
            mid.z -= 0.035f + lane * 0.008f;
            var anchors = new List<Vector3>();
            foreach (var point in left)
                if (anchors.Count == 0 || (point - anchors[anchors.Count-1]).sqrMagnitude > 0.000001f) anchors.Add(point);
            anchors.Add(mid);
            for (int i = right.Length - 1; i >= 0; --i)
                if ((right[i] - anchors[anchors.Count-1]).sqrMagnitude > 0.000001f) anchors.Add(right[i]);

            var path = new List<Vector3>();
            path.Add(anchors[0]);
            // Round each bend with a quadratic Bezier inside the two adjacent segments.
            const int bendSegments = 10;
            for (int i = 1; i < anchors.Count - 1; ++i)
            {
                Vector3 incoming = anchors[i - 1] - anchors[i];
                Vector3 outgoing = anchors[i + 1] - anchors[i];
                // Equal trim keeps the curve broad even when adjacent segments have different lengths.
                float trim = Mathf.Min(0.035f, 0.45f * Mathf.Min(incoming.magnitude, outgoing.magnitude));
                Vector3 before = anchors[i] + incoming.normalized * trim;
                Vector3 after = anchors[i] + outgoing.normalized * trim;
                for (int j = 0; j <= bendSegments; ++j)
                {
                    float t = (float)j / bendSegments;
                    path.Add(Vector3.Lerp(Vector3.Lerp(before, anchors[i], t),
                                          Vector3.Lerp(anchors[i], after, t), t));
                }
            }
            path.Add(anchors[anchors.Count - 1]);
            Mesh mesh = BuildCableMesh(path, wire.transform);
            wire.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = wire.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = cableMaterial;
            renderer.SetPropertyBlock(props);
            return new Cord { a = a, b = b, model = wire, mesh = mesh };
        }

        private Vector3 InstallPlug(BenchControl socket, Transform parent, MaterialPropertyBlock props)
        {
            GameObject plug = Instantiate(plugPrefab, parent);
            plug.transform.SetPositionAndRotation(socket.transform.position, socket.transform.rotation);
            plug.GetComponent<MeshRenderer>().SetPropertyBlock(props);
            plug.SetActive(true);
            Bounds bounds = plug.GetComponent<MeshFilter>().sharedMesh.bounds;
            // The plug's rear lies on its local -Z axis. Overlap the neck by 1 mm.
            return plug.transform.TransformPoint(new Vector3(bounds.center.x, bounds.center.y, bounds.min.z + 0.001f));
        }

        private static Mesh BuildCableMesh(List<Vector3> path, Transform space)
        {
            const int sides = 10;
            const float radius = 0.00175f;
            var vertices = new Vector3[path.Count * sides];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[(path.Count - 1) * sides * 6];
            Vector3 previous = (path[1] - path[0]).normalized;
            Vector3 radial = Vector3.Cross(previous, Mathf.Abs(previous.y) < 0.9f ? Vector3.up : Vector3.right).normalized;

            for (int i = 0; i < path.Count; ++i)
            {
                Vector3 tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                radial = Quaternion.FromToRotation(previous, tangent) * radial;
                Vector3 binormal = Vector3.Cross(tangent, radial).normalized;
                radial = Vector3.Cross(binormal, tangent).normalized;
                previous = tangent;
                for (int j = 0; j < sides; ++j)
                {
                    float angle = j * (2f * Mathf.PI / sides);
                    Vector3 normal = Mathf.Cos(angle) * radial + Mathf.Sin(angle) * binormal;
                    int a = i * sides + j, b = i * sides + (j + 1) % sides;
                    vertices[a] = space.InverseTransformPoint(path[i] + normal * radius);
                    normals[a] = space.InverseTransformDirection(normal);
                    if (i == path.Count - 1) continue;
                    int t = a * 6;
                    triangles[t] = a;
                    triangles[t + 1] = b;
                    triangles[t + 2] = a + sides;
                    triangles[t + 3] = b;
                    triangles[t + 4] = b + sides;
                    triangles[t + 5] = a + sides;
                }
            }

            var mesh = new Mesh { name = "Измерительный провод", vertices = vertices, normals = normals, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
