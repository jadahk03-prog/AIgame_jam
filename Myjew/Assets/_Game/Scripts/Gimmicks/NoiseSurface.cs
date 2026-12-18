using UnityEngine;

namespace LightEscape.Gimmicks
{
    public enum SurfaceKind { Twig, FrozenPuddle, MetalCan }

    [RequireComponent(typeof(BoxCollider))]
    public sealed class NoiseSurface : MonoBehaviour
    {
        [SerializeField] SurfaceKind kind;
        [SerializeField] float twig = 9, quietTwig = 3, ice = 10, quietIce = 6, metal = 8;
        public void Configure(SurfaceKind value) => kind = value;
        public SurfaceKind Kind => kind;
        public float Radius(bool low) => kind switch
        {
            SurfaceKind.Twig => low ? quietTwig : twig,
            SurfaceKind.FrozenPuddle => low ? quietIce : ice,
            _ => metal
        };
    }
}
