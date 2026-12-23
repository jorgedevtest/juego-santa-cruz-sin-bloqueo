using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace SCZ.Editor
{
    [ScriptedImporter(2, "scz")]
    public class CityImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            var city = ScriptableObject.CreateInstance<CityData>();
            city.name = "Santa Cruz · v002";
            using var file = File.OpenRead(context.assetPath);
            using var data = new GZipStream(file, CompressionMode.Decompress);
            using var input = new BinaryReader(data);
            if (new string(input.ReadChars(4)) != "SCZ2") throw new InvalidDataException("SCZ2");
            city.meshes = new Mesh[ReadCount(input, 512)];
            for (int i = 0; i < city.meshes.Length; ++i)
            {
                string label = Encoding.UTF8.GetString(input.ReadBytes(input.ReadUInt16()));
                var positions = new Vector3[ReadCount(input, 4000000)];
                var indices = new int[ReadCount(input, 12000000)];
                bool facade = input.ReadBoolean();
                for (int j=0; j<positions.Length; j++)
                    positions[j] = new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                var colors = new Color32[positions.Length];
                for (int j=0; j<colors.Length; j++)
                    colors[j] = new Color32(input.ReadByte(), input.ReadByte(), input.ReadByte(), input.ReadByte());
                var mesh = new Mesh { name = label, indexFormat = positions.Length > 65534 ?
                    IndexFormat.UInt32 : IndexFormat.UInt16, vertices = positions, colors32 = colors };
                if (facade)
                {
                    var uv = new Vector2[positions.Length];
                    for (int j=0; j<uv.Length; j++) uv[j] = new Vector2(input.ReadSingle(),input.ReadSingle());
                    mesh.uv = uv;
                }
                var bytes = input.ReadBytes(indices.Length * 4);
                if (bytes.Length != indices.Length * 4) throw new EndOfStreamException();
                Buffer.BlockCopy(bytes,0,indices,0,bytes.Length);
                mesh.triangles = indices;
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                city.meshes[i] = mesh;
                context.AddObjectToAsset(label, mesh);
            }
            city.trees = new Vector4[ReadCount(input, 100000)];
            city.species = new byte[city.trees.Length];
            for (int i=0; i<city.trees.Length; ++i)
            {
                city.trees[i] = new Vector4(input.ReadSingle(),input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                city.species[i] = (byte)input.ReadSingle();
            }
            context.AddObjectToAsset("SCZ",city);
            context.SetMainObject(city);
        }

        static int ReadCount(BinaryReader r, int maximum)
        {
            int n = r.ReadInt32();
            if (n < 0 || n > maximum) throw new InvalidDataException("Conteo SCZ fuera de rango.");
            return n;
        }
    }
}
