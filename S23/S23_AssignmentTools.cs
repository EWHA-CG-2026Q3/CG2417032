using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Editor helpers only. The surface itself still uses the professor's patch script.
public static class S23_AssignmentTools
{
    static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/S23"))
            AssetDatabase.CreateFolder("Assets", "S23");
    }

    [MenuItem("Tools/S23/1 - Fit Canopy To Pavilion Roof")]
    public static void FitCanopy()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("S23", "Stop Play mode first.", "OK");
            return;
        }
        S23_BilinearPatch_Finish patch = null;
        GameObject roof = null;
        foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (!go.scene.IsValid() || !go.scene.isLoaded || EditorUtility.IsPersistent(go)) continue;
            if (go.name == "S23_Canopy") patch = go.GetComponent<S23_BilinearPatch_Finish>();
            if (go.name == "Pavilion_Roof") roof = go;
        }
        if (patch == null || roof == null || patch.corner00 == null || patch.corner10 == null ||
            patch.corner01 == null || patch.corner11 == null)
        {
            EditorUtility.DisplayDialog("S23", "Need S23_Canopy with four assigned corners and Pavilion_Roof in the current scene.", "OK");
            return;
        }
        Renderer[] renderers = roof.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        if (bounds.size.x < 0.01f || bounds.size.z < 0.01f) return;
        EnsureFolder();
        Undo.RecordObject(patch.transform, "Place canopy");
        patch.transform.position = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        patch.transform.rotation = Quaternion.identity;
        patch.transform.localScale = Vector3.one;
        float lift = Mathf.Max(0.4f, Mathf.Min(bounds.size.x, bounds.size.z) * 0.12f);
        Transform[] corners = {patch.corner00, patch.corner10, patch.corner01, patch.corner11};
        Vector3[] points = {
            new Vector3(bounds.min.x, bounds.min.y + lift, bounds.min.z),
            new Vector3(bounds.max.x, bounds.min.y, bounds.min.z),
            new Vector3(bounds.min.x, bounds.min.y, bounds.max.z),
            new Vector3(bounds.max.x, bounds.min.y + lift, bounds.max.z)
        };
        for (int i = 0; i < corners.Length; i++)
        {
            Undo.RecordObject(corners[i], "Shape canopy");
            corners[i].position = points[i];
            EditorUtility.SetDirty(corners[i]);
        }
        Undo.RecordObject(patch, "Subdivide canopy");
        patch.uSegments = patch.vSegments = 10;
        MeshRenderer renderer = patch.GetComponent<MeshRenderer>();
        if (renderer == null) renderer = Undo.AddComponent<MeshRenderer>(patch.gameObject);
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) return;
        Material material = new Material(lit);
        material.name = "Mat_S23_Canopy_Both";
        material.SetColor("_BaseColor", new Color(0.72f, 0.52f, 0.30f, 1f));
        material.SetFloat("_Cull", 0f);
        material.SetFloat("_Smoothness", 0.15f);
        AssetDatabase.CreateAsset(material, AssetDatabase.GenerateUniqueAssetPath("Assets/S23/Mat_S23_Canopy_Both.mat"));
        Undo.RecordObject(renderer, "Canopy material");
        renderer.sharedMaterial = material;
        Undo.RecordObject(roof, "Hide original roof");
        roof.SetActive(false);
        EditorUtility.SetDirty(patch);
        EditorSceneManager.MarkSceneDirty(patch.gameObject.scene);
        Selection.activeGameObject = patch.gameObject;
        EditorApplication.QueuePlayerLoopUpdate();
        SceneView.RepaintAll();
        if (SceneView.lastActiveSceneView != null)
            SceneView.lastActiveSceneView.Frame(bounds, false);
    }

    [MenuItem("Tools/S23/2 - Create Colored Shader Demo")]
    public static void CreateDemo()
    {
        if (Application.isPlaying) return;
        Shader shader = Shader.Find("CG/S23_ToonOutlineVertexColor");
        if (shader == null)
        {
            EditorUtility.DisplayDialog("S23", "Import S23_ToonOutlineVertexColor.shader first and check Console errors.", "OK");
            return;
        }
        EnsureFolder();
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Undo.RegisterCreatedObjectUndo(go, "Create shader demo");
        go.name = "S23_ShaderDemo";
        go.transform.position = new Vector3(0f, 1.8f, -1f);
        MeshFilter filter = go.GetComponent<MeshFilter>();
        Mesh mesh = Object.Instantiate(filter.sharedMesh);
        mesh.name = "S23_ColoredSphere";
        Vector3[] vertices = mesh.vertices;
        Color[] colors = new Color[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            float t = Mathf.InverseLerp(mesh.bounds.min.y, mesh.bounds.max.y, vertices[i].y);
            colors[i] = Color.Lerp(new Color(0.15f, 0.35f, 1f), new Color(1f, 0.25f, 0.3f), t);
        }
        mesh.colors = colors;
        AssetDatabase.CreateAsset(mesh, AssetDatabase.GenerateUniqueAssetPath("Assets/S23/S23_ColoredSphere.asset"));
        filter.sharedMesh = mesh;
        Material material = new Material(shader);
        material.name = "Mat_S23_ToonOutlineVertexColor";
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Ambient", 0.35f);
        material.SetFloat("_ToonSteps", 3f);
        material.SetColor("_OutlineColor", Color.black);
        material.SetFloat("_OutlineWidth", 0.02f);
        AssetDatabase.CreateAsset(material, AssetDatabase.GenerateUniqueAssetPath("Assets/S23/Mat_S23_ToonOutlineVertexColor.mat"));
        go.GetComponent<MeshRenderer>().sharedMaterials = new[] { material };
        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
    }
}
