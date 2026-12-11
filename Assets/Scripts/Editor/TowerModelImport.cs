using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Import settings for the models made in Blender (Tools/blender, the tower-art skill): the towers,
// and since 2026-12-10 the board's pieces (walls, rocks, ore, the keep) in Resources/Environment.
//
// Blender's FBX exporter turns Blender's axes (Z up) into Unity's (Y up) by putting a rotation
// on every top-level node: Base, LevelRing and Turret would each come in turned 90 degrees
// about X. TowerView turns Turret about the vertical axis and expects its +Z to be the
// barrel's direction, so here every node's rotation is folded into its mesh and the node is
// left with rotation 0 and scale 1, at the same place. Nothing moves in the world.
//
// Simpler ways were tried with the cannon (2026-12-10) and failed:
// - Blender's "bake space transform" export option put every child of Turret in the wrong
//   place (rotated and offset by the turret's height), at any depth of the hierarchy.
// - Unity's own "bake axis conversion" alone leaves the exporter's node rotations in place.
//   It is still turned on below, because without it the towers face -Z.
//
// Editor only; this is view work and touches no rule.
public class TowerModelImport : AssetPostprocessor
{
    private static readonly string[] Folders = { "Assets/Resources/Towers/", "Assets/Resources/Environment/" };

    private bool Ours()
    {
        foreach (string folder in Folders) if (assetPath.StartsWith(folder)) return true;
        return false;
    }

    void OnPreprocessModel()
    {
        if (!Ours()) return;
        var importer = (ModelImporter)assetImporter;
        // On, and set here for every tower: with it off the towers came in facing -Z. It was
        // first found by accident (2026-12-10): the cannon kept it on from an earlier version
        // of this script, the other towers did not, and only the cannon faced +Z.
        importer.bakeAxisConversion = true;
        importer.useFileScale = true;
        importer.globalScale = 1f;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.None;
        // The ground's slabs are merged into larger meshes at run time (GroundView, 2026-12-11),
        // which a built player can do only with meshes it may read.
        string file = System.IO.Path.GetFileName(assetPath);
        if (file.StartsWith("Ground_") || file.StartsWith("Beyond_")) importer.isReadable = true;
    }

    void OnPostprocessModel(GameObject model)
    {
        if (!Ours()) return;

        // Read every node's place and turn first: changing a parent moves its children.
        var nodes = new List<Transform>(model.GetComponentsInChildren<Transform>(true));
        // The root is Unity's own and unrotated, except in a file of a single mesh (a wall or a
        // rock): Unity makes that mesh the root, and it carries the exporter's turn like any node.
        if (model.GetComponent<MeshFilter>() == null) nodes.Remove(model.transform);
        var positions = new Dictionary<Transform, Vector3>();
        var turns = new Dictionary<Transform, Matrix4x4>();
        foreach (var t in nodes)
        {
            positions[t] = t.position;
            Matrix4x4 m = t.localToWorldMatrix;
            m.SetColumn(3, new Vector4(0f, 0f, 0f, 1f)); // rotation and scale only
            turns[t] = m;
        }

        // GetComponentsInChildren lists parents before their children.
        foreach (var t in nodes)
        {
            var filter = t.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
                Bake(filter.sharedMesh, turns[t]);
            t.rotation = Quaternion.identity;
            t.localScale = Vector3.one;
            t.position = positions[t];
        }
    }

    private static void Bake(Mesh mesh, Matrix4x4 m)
    {
        Matrix4x4 normalMatrix = m.inverse.transpose;
        var vertices = mesh.vertices;
        for (int i = 0; i < vertices.Length; i++) vertices[i] = m.MultiplyPoint3x4(vertices[i]);
        var normals = mesh.normals;
        for (int i = 0; i < normals.Length; i++) normals[i] = normalMatrix.MultiplyVector(normals[i]).normalized;
        var tangents = mesh.tangents;
        for (int i = 0; i < tangents.Length; i++)
        {
            Vector3 v = m.MultiplyVector(new Vector3(tangents[i].x, tangents[i].y, tangents[i].z)).normalized;
            tangents[i] = new Vector4(v.x, v.y, v.z, tangents[i].w);
        }
        mesh.vertices = vertices;
        mesh.normals = normals;
        if (tangents.Length > 0) mesh.tangents = tangents;
        // a mirroring turn would turn every face inside out
        if (m.determinant < 0f)
        {
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var tris = mesh.GetTriangles(s);
                for (int i = 0; i < tris.Length; i += 3) { int a = tris[i]; tris[i] = tris[i + 1]; tris[i + 1] = a; }
                mesh.SetTriangles(tris, s);
            }
        }
        mesh.RecalculateBounds();
    }
}
