using System;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>"Fotos" aus dem Archiv, die der Szenen-Builder aus 3D-Kulissen gerendert hat.</summary>
    public class PhotoLibrary : MonoBehaviour
    {
        [Serializable]
        public struct Photo
        {
            public string key;
            public Texture2D texture;
        }

        public Photo[] photos;

        void Awake()
        {
            foreach (var photo in photos)
                if (photo.texture != null) ProceduralImages.Override(photo.key, photo.texture);
        }
    }
}
