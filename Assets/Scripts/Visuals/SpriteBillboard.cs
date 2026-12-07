using UnityEngine;

namespace SmashPixel
{
    public sealed class SpriteBillboard : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        public void Configure(Camera camera) => targetCamera = camera;
        private void LateUpdate()
        {
            if (targetCamera != null) transform.rotation = targetCamera.transform.rotation;
        }
    }
}
