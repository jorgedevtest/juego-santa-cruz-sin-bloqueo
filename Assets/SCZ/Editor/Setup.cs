using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace SCZ.Editor
{
    public static class Setup
    {
        public const string Folder="Assets/SCZ/", SceneFile="Assets/Scenes/SinBloqueo.unity";
        static T Load<T>(string key) where T:UnityEngine.Object
        {
            var a=AssetDatabase.LoadAssetAtPath<T>(Folder+key);
            if(!a)throw new InvalidOperationException("Falta "+key);
            return a;
        }
        static Material Create(string file,Shader shader,bool urban)
        {
            var path=Folder+"Art/"+file+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat)return mat;
            mat=new Material(shader);
            if(urban)mat.SetFloat("_City",1);
            AssetDatabase.CreateAsset(mat,path);
            return mat;
        }

        [MenuItem("SCZ/Abrir Santa Cruz sin bloqueo")]
        public static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Salí de Play antes de abrir la escena.");
            if(SceneManager.GetActiveScene().path==SceneFile)return;
            for(int i=0;i<SceneManager.sceneCount;i++)
                if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Hay cambios sin guardar en la escena actual.");
            if(File.Exists(SceneFile))
            {
                EditorSceneManager.OpenScene(SceneFile);
                return;
            }
            var city=Load<CityData>("Ciudad/SantaCruz.scz");
            if(city.meshes.Length<100 || city.meshes.Any(x=>!x))throw new InvalidOperationException("Importación incompleta.");
            var shader=Load<Shader>("Art/ColorDeBarrio.shader");
            var flat=Create("Ciudad",shader,true);
            var sky=Create("Cielo",Load<Shader>("Art/Horizonte.shader"),false);
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var cam=new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag="MainCamera";
            cam.gameObject.AddComponent<AudioListener>();
            cam.nearClipPlane=.15f;cam.farClipPlane=550;
            cam.transform.SetPositionAndRotation(new Vector3(-108,22,1395),Quaternion.Euler(18,-40,0));
            cam.clearFlags=CameraClearFlags.Skybox;
            cam.allowHDR=false;
            var sun=new GameObject("Sol de la mañana").AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.shadows=LightShadows.Soft;
            sun.intensity=1;
            sun.shadowStrength=.9f;
            sun.shadowBias=.085f;
            sun.shadowNormalBias=.24f;
            sun.transform.rotation=Quaternion.Euler(49,-38,0);
            RenderSettings.sun=sun;RenderSettings.skybox=sky;
            var g=new GameObject("Santa Cruz sin bloqueo").AddComponent<Game>();
            g.paint=shader;g.horizon=sky;g.city=city;g.eye=cam;g.sun=sun;
            g.regular=Load<Font>("Fonts/barlow-Barlow-SemiBold.ttf");
            g.condensed=Load<Font>("Fonts/barlowcondensed-BarlowCondensed-ExtraBold.ttf");
            g.italic=Load<Font>("Fonts/barlow-Barlow-BlackItalic.ttf");
            g.radio=Enumerable.Range(1,5).Select(i=>Load<AudioClip>("Radio/FM"+i+".wav")).ToArray();
            g.blocks=new GameObject("SCZ · Centro y anillos v002").transform;
            foreach(var mesh in city.meshes)
            {
                var tr=Kit.Node(g.blocks,mesh.name);
                tr.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=tr.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=flat;
                renderer.lightProbeUsage=LightProbeUsage.Off;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                if(mesh.bounds.size.y<.29f) renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            if(!EditorSceneManager.SaveScene(scene,SceneFile))throw new IOException("No se pudo guardar la escena");
            var current=EditorBuildSettings.scenes.Where(x=>x.path!=SceneFile);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(SceneFile,true)}.Concat(current).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"SCZ lista | {city.meshes.Length} mallas | {city.trees.Length} árboles | {g.radio.Length} capítulos");
        }

        [MenuItem("SCZ/Compilar para Windows")]
        public static void Build()
        {
            Open();
            if(SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Guardá la escena antes de compilar.");
            string relative="Builds/Windows/Santa Cruz sin bloqueo.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(relative));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{SceneFile},locationPathName=relative,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None
            });
            if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Build SCZ: "+report.summary.result+" / "+report.summary.totalErrors);
            foreach(var notice in Directory.GetFiles(Folder+"Fonts","*OFL.txt"))
                File.Copy(notice,Path.Combine("Builds/Windows",Path.GetFileName(notice)),true);
            Debug.Log($"SCZ Windows OK | {report.summary.totalSize} bytes | {report.summary.totalErrors} errores");
        }
    }
}
