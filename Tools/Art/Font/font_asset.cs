using UnityEngine; using UnityEditor; using System.Linq;
if (!Application.dataPath.EndsWith("/Tukyowave/Assets") || Application.isPlaying) return "wrong project or playing";
string path = "Assets/Scripts/ScriptableObjects/UI/PixelFontData_Main.asset";
string[] l = System.IO.File.ReadAllLines("Tools/Output/font_export.txt");
PixelFontData f = AssetDatabase.LoadAssetAtPath<PixelFontData>(path);
if (f == null) { f = ScriptableObject.CreateInstance<PixelFontData>(); AssetDatabase.CreateAsset(f, path); }
f.shader = Shader.Find("Custom/PixelText_Shader");
f.characters = new string(l[0].Split(',').Select(s => (char)int.Parse(s)).ToArray());
f.widths = l[1].Split(',').Select(int.Parse).ToArray();
f.pixels = l[2].Select(c => (byte)(c == '#' ? 1 : 0)).ToArray();
EditorUtility.SetDirty(f); AssetDatabase.SaveAssetIfDirty(f);
return f.characters.Length + " characters, strip " + f.pixels.Length / f.height + ", shader " + f.shader;
