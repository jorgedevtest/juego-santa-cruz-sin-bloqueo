using UnityEngine;

namespace SCZ
{
    // Coordenadas métricas de Blender. X este, Y altura, Z norte.
    public sealed class CityData : ScriptableObject
    {
        public Mesh[] meshes;
        public Vector4[] trees;
        public byte[] species;
    }
}
