using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SmokeYourHeartOut.Editor
{
    public sealed class FarmArtReview : EditorWindow
    {
        const string Folder = "Assets/Resources/Textures/Generated";
        static readonly string[] Maps = { "basecolor", "normal", "height", "roughness", "ao" };
        static readonly string[] Labels = { "Colour", "Normal", "Height", "Roughness", "Occlusion" };
        string[] _materials;
        int _material, _map;
        bool _showCapture;
        Texture2D _capture;

        [MenuItem("Smoke Your Heart Out/Art review")]
        public static void Open()
        {
            var window = GetWindow<FarmArtReview>("Farm art",true,typeof(SceneView));
            window.minSize = new Vector2(420,340);
            window.Reload();
            window.Focus();
        }

        void OnEnable() => Reload();
        void OnProjectChange() => Reload();
        void OnDisable() { if (_capture) DestroyImmediate(_capture); }

        void Reload()
        {
            _materials=Directory.GetDirectories(Folder).Where(d=>File.Exists(Path.Combine(d,Path.GetFileName(d)+"_basecolor.png")))
                .OrderByDescending(d=>File.GetLastWriteTimeUtc(Path.Combine(d,Path.GetFileName(d)+"_basecolor.png")))
                .Select(Path.GetFileName).ToArray();
            _material=0;
            _map=0;
            _showCapture=false;
            Repaint();
        }

        void OnGUI()
        {
            if(_materials==null || _materials.Length==0) return;
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                _material=EditorGUILayout.Popup(_material,_materials,EditorStyles.toolbarPopup);
                if(GUILayout.Button("Material",EditorStyles.toolbarButton)) _showCapture=false;
                if(GUILayout.Button("Game capture",EditorStyles.toolbarButton))
                {
                    string path=EditorUtility.OpenFilePanel("Open a farm capture",Path.GetFullPath("Builds/Review"),"png");
                    if(!string.IsNullOrEmpty(path)) LoadFrame(path);
                }
            }
            if(!_showCapture) _map=GUILayout.Toolbar(_map,Labels);
            string key=_materials[_material];
            Texture2D texture=_showCapture?_capture:AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{key}/{key}_{Maps[_map]}.png");
            if(!texture) return;
            GUILayout.Label($"{texture.name}    {texture.width} × {texture.height}    {texture.format}",EditorStyles.boldLabel);
            var rect=GUILayoutUtility.GetRect(10,10000,10,10000,GUILayout.ExpandHeight(true));
            EditorGUI.DrawPreviewTexture(rect,texture,null,ScaleMode.ScaleToFit);
        }

        public void LoadFrame(string path)
        {
            if(_capture) DestroyImmediate(_capture);
            _capture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            _capture.name=Path.GetFileName(path);
            _showCapture=_capture.LoadImage(File.ReadAllBytes(path),true);
            Repaint();
        }
    }
}
