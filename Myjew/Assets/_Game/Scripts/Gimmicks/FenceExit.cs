using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Gimmicks
{
    [RequireComponent(typeof(BoxCollider), typeof(VisualSlot))]
    public sealed class FenceExit : MonoBehaviour
    {
        [SerializeField] Transform cutters;
        [SerializeField] Light spark;
        [SerializeField, Min(.1f)] float cutDuration = .42f;
        [SerializeField] float pickupRadius = 1.05f;
        [SerializeField] float reach = 2.45f;
        [SerializeField] float noiseRadius = 8;
        BoxCollider barrier;
        Transform mesh;
        Vector3 toolStart;
        Quaternion toolRotation;
        PlayerController holder;
        float progress;

        public bool IsCutting { get; private set; }
        public bool Open { get; private set; }
        public bool InReach => holder && !Open && !IsCutting &&
            Mathf.Abs(holder.transform.position.x - transform.position.x) <= reach;

        public void Configure(Light flash) => spark = flash;
        public void Link(Transform tool) => cutters = tool;

        void Awake()
        {
            barrier = GetComponent<BoxCollider>();
            mesh = GetComponent<VisualSlot>().Visual;
            if (!cutters) return;
            toolStart = cutters.position;
            toolRotation = cutters.rotation;
        }

        void OnEnable() => GameEvents.OnPlayerCaught += ResetExit;
        void OnDisable() => GameEvents.OnPlayerCaught -= ResetExit;

        void ResetExit(PlayerController player)
        {
            if (!cutters) return;
            holder = null;
            progress = 0;
            IsCutting = Open = false;
            mesh.localScale = Vector3.one;
            barrier.enabled = true;
            spark.enabled = false;
            cutters.SetPositionAndRotation(toolStart,toolRotation);
            cutters.gameObject.SetActive(true);
        }

        public bool TryCollect(PlayerController player)
        {
            if (!cutters || Open || holder || Mathf.Abs(player.transform.position.x-toolStart.x) > pickupRadius)
                return false;
            holder = player;
            cutters.gameObject.SetActive(false);
            return true;
        }

        public bool TryCut()
        {
            if (!InReach) return false;
            IsCutting = true;
            cutters.gameObject.SetActive(true);
            NoiseSystem.Emit(transform.position,noiseRadius);
            return true;
        }

        void Update()
        {
            if (!IsCutting) return;
            progress = Mathf.Min(1,progress + Time.deltaTime / cutDuration);
            var hand = holder.transform.position + new Vector3(.24f,.9f,-.33f);
            var contact = transform.position + new Vector3(-.12f,1.12f,-.38f);
            cutters.position = Vector3.Lerp(hand,contact,Mathf.SmoothStep(0,1,progress/.35f));
            cutters.rotation = Quaternion.Euler(0,0,Mathf.Lerp(-55,-105,progress));
            spark.enabled = progress > .25f && progress < .64f;
            float drop = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.4f,1,progress));
            mesh.localScale = new Vector3(1,1-.985f*drop,1);
            if (progress < 1) return;
            barrier.enabled = false;
            cutters.gameObject.SetActive(false);
            IsCutting = false;
            Open = true;
        }
    }
}
