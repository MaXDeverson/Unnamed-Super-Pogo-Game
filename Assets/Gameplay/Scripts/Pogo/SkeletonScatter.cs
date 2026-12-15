using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Breaks the skeleton into its bones: every separate piece of its meshes becomes a body of its own, in the pose the
/// skeleton is in, and the skeleton itself goes away.
/// </summary>
/// <remarks>
/// The meshes of the skeleton must have Read/Write on in their import settings. The pieces are worked out beforehand, so
/// that the crash itself only has to put them together.
/// </remarks>
public class SkeletonScatter : MonoBehaviour
{
    /// <summary>A piece of a mesh that hangs together: which vertices it takes, and the bone most of them follow.</summary>
    private class Piece
    {
        public SkinnedMeshRenderer Source;
        public Transform Bone;
        public readonly List<int> Vertices = new List<int>();
        public readonly List<int> Triangles = new List<int>();
    }

    private const float MinColliderSize = 0.02f;

    [Tooltip("The skeleton with its Animator and meshes. Switched off when it falls apart.")]
    [SerializeField] private GameObject _skeleton;

    [SerializeField] private PogoRider _rider;

    [Tooltip("The collider that stands for the skeleton while it is in one piece.")]
    [SerializeField] private Collider _riderCollider;

    [Header("Burst")]
    [Tooltip("How fast the bones fly apart to the sides, m/s.")]
    [SerializeField, Min(0f)] private float _sideSpeed = 2.5f;

    [Tooltip("How fast the bones fly up, m/s.")]
    [SerializeField, Min(0f)] private float _upSpeed = 3f;

    [Tooltip("How fast the bones spin, degrees per second.")]
    [SerializeField, Min(0f)] private float _spinSpeed = 500f;

    [Header("Bones")]
    [SerializeField, Min(0.01f)] private float _boneMass = 0.5f;
    [SerializeField] private PhysicsMaterial _boneMaterial;

    [Tooltip("The layer of the bones. Keep it out of the obstacles of the camera.")]
    [SerializeField, Range(0, 31)] private int _boneLayer = 2;

    private readonly List<Piece> _pieces = new List<Piece>();
    private readonly List<Mesh> _meshes = new List<Mesh>();

    private bool _isScattered;

    private void Awake()
    {
        foreach (SkinnedMeshRenderer source in _skeleton.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (source.sharedMesh.isReadable)
                FindPieces(source);
            else
                Debug.LogError($"[SkeletonScatter] Turn Read/Write on for the mesh {source.sharedMesh.name}.", source);
        }
    }

    private void OnDestroy()
    {
        foreach (Mesh mesh in _meshes)
            Destroy(mesh);
    }

    public void Scatter()
    {
        if (_isScattered)
            return;

        _isScattered = true;
        _rider.enabled = false;
        _riderCollider.enabled = false;

        Transform parent = new GameObject("SkeletonBones").transform;
        SkinnedMeshRenderer source = null;
        var pose = new Mesh();
        Vector3[] vertices = null;
        Vector3[] normals = null;
        Vector2[] uv = null;
        Color32[] colors = null;

        // The pieces of one mesh go in a row.
        foreach (Piece piece in _pieces)
        {
            if (piece.Source != source)
            {
                source = piece.Source;
                source.BakeMesh(pose, true);
                vertices = pose.vertices;
                normals = pose.normals;
                uv = source.sharedMesh.uv;
                colors = source.sharedMesh.colors32;
            }

            CreateBone(piece, vertices, normals, uv, colors, parent);
        }

        Destroy(pose);
        _skeleton.SetActive(false);
    }

    private void CreateBone(Piece piece, Vector3[] vertices, Vector3[] normals, Vector2[] uv, Color32[] colors, Transform parent)
    {
        // In the axes of the bone the box fits a long piece tightly, whichever way it is turned.
        Transform source = piece.Source.transform;
        Quaternion rotation = piece.Bone.rotation;
        Quaternion toBone = Quaternion.Inverse(rotation);

        int count = piece.Vertices.Count;
        var boneVertices = new Vector3[count];
        var boneNormals = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            int vertex = piece.Vertices[i];
            boneVertices[i] = toBone * source.TransformPoint(vertices[vertex]);
            boneNormals[i] = toBone * source.TransformDirection(normals[vertex]);
        }

        Bounds bounds = GeometryUtility.CalculateBounds(boneVertices, Matrix4x4.identity);
        for (int i = 0; i < count; i++)
            boneVertices[i] -= bounds.center;

        var mesh = new Mesh { name = piece.Bone.name };
        mesh.vertices = boneVertices;
        mesh.normals = boneNormals;
        if (uv.Length > 0)
            mesh.uv = Pick(uv, piece.Vertices);
        if (colors.Length > 0)
            mesh.colors32 = Pick(colors, piece.Vertices);
        mesh.SetTriangles(piece.Triangles, 0);
        _meshes.Add(mesh);

        var bone = new GameObject(piece.Bone.name) { layer = _boneLayer };
        bone.transform.SetParent(parent);
        bone.transform.SetPositionAndRotation(rotation * bounds.center, rotation);
        bone.AddComponent<MeshFilter>().sharedMesh = mesh;

        var view = bone.AddComponent<MeshRenderer>();
        view.sharedMaterial = piece.Source.sharedMaterial;
        view.shadowCastingMode = piece.Source.shadowCastingMode;

        var box = bone.AddComponent<BoxCollider>();
        box.center = Vector3.zero;
        box.size = Vector3.Max(bounds.size, Vector3.one * MinColliderSize);
        box.sharedMaterial = _boneMaterial;

        Throw(bone.AddComponent<Rigidbody>());
    }

    private void Throw(Rigidbody body)
    {
        body.mass = _boneMass;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        // The bones start inside each other: without the limit the physics would shoot them apart.
        body.maxDepenetrationVelocity = 1f;

        Vector3 side = Vector3.ProjectOnPlane(body.position - transform.position, Vector3.up).normalized;
        side = (side + Random.insideUnitSphere).normalized * (_sideSpeed * Random.Range(0.3f, 1f));
        side.y = _upSpeed * Random.Range(0f, 1f);

        body.linearVelocity = side;
        body.angularVelocity = Random.insideUnitSphere * (_spinSpeed * Mathf.Deg2Rad);
    }

    private static T[] Pick<T>(T[] all, List<int> indices)
    {
        var picked = new T[indices.Count];
        for (int i = 0; i < picked.Length; i++)
            picked[i] = all[indices[i]];
        return picked;
    }

    /// <summary>Splits the mesh into the parts that are not joined by a single triangle.</summary>
    private void FindPieces(SkinnedMeshRenderer source)
    {
        Vector3[] vertices = source.sharedMesh.vertices;
        int[] triangles = source.sharedMesh.triangles;
        BoneWeight[] weights = source.sharedMesh.boneWeights;
        Transform[] bones = source.bones;

        var links = new int[vertices.Length];
        // A hard edge or a seam of the texture doubles the vertices: those in one place belong together.
        var places = new Dictionary<Vector3, int>(vertices.Length);
        for (int i = 0; i < vertices.Length; i++)
        {
            links[i] = i;
            if (places.TryGetValue(vertices[i], out int same))
                links[i] = same;
            else
                places.Add(vertices[i], i);
        }

        for (int i = 0; i < triangles.Length; i += 3)
        {
            links[FindRoot(links, triangles[i])] = FindRoot(links, triangles[i + 1]);
            links[FindRoot(links, triangles[i + 1])] = FindRoot(links, triangles[i + 2]);
        }

        var pieces = new Dictionary<int, Piece>();
        var newIndices = new int[vertices.Length];
        var boneVotes = new Dictionary<(Piece, int), float>();
        var bestVotes = new Dictionary<Piece, float>();
        for (int i = 0; i < vertices.Length; i++)
        {
            int root = FindRoot(links, i);
            if (!pieces.TryGetValue(root, out Piece piece))
            {
                piece = new Piece { Source = source };
                pieces.Add(root, piece);
                bestVotes.Add(piece, 0f);
                _pieces.Add(piece);
            }

            newIndices[i] = piece.Vertices.Count;
            piece.Vertices.Add(i);

            var key = (piece, weights[i].boneIndex0);
            boneVotes.TryGetValue(key, out float votes);
            votes += weights[i].weight0;
            boneVotes[key] = votes;
            if (votes > bestVotes[piece])
            {
                bestVotes[piece] = votes;
                piece.Bone = bones[weights[i].boneIndex0];
            }
        }

        foreach (int vertex in triangles)
            pieces[FindRoot(links, vertex)].Triangles.Add(newIndices[vertex]);
    }

    private static int FindRoot(int[] links, int vertex)
    {
        while (links[vertex] != vertex)
        {
            links[vertex] = links[links[vertex]];
            vertex = links[vertex];
        }

        return vertex;
    }
}
